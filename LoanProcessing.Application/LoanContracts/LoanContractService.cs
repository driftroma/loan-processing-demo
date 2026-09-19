using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts.Commands;
using LoanProcessing.Application.LoanContracts.Dtos;
using LoanProcessing.Application.LoanContracts.Mappers;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Application.Snapshots;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;
using Microsoft.Extensions.Logging;

namespace LoanProcessing.Application.LoanContracts;

public class LoanContractService : ILoanContractHandler
{
    private readonly ILoanContractRepository _loanContractRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IPaymentQueryRepository _paymentQueryRepository;
    private readonly ILoanContractQueryRepository  _loanContractQueryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ILogger<LoanContractService> _logger;

    public LoanContractService(
        ILoanContractRepository loanContractRepository,
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork,
        IClock clock,
        IPaymentQueryRepository paymentQueryRepository,
        ILogger<LoanContractService> logger,
        ILoanContractQueryRepository loanContractQueryRepository)
    {
        _loanContractRepository = loanContractRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _paymentQueryRepository = paymentQueryRepository;
        _logger = logger;
        _loanContractQueryRepository = loanContractQueryRepository;
    }

    public async Task<Result<Guid>> CreateFromApplicationAsync(
        CreateLoanContractCommand command,
        CancellationToken cancellationToken = default)
    {
        var existsContract =
            await _loanContractQueryRepository.GetByApplicationIdAsync(
                command.LoanApplicationId,
                cancellationToken: cancellationToken);
        if (existsContract is not null)
        {
            _logger.LogDebug(
                "Idempotent loan contract creation replay: returning existing " +
                "loan contract {LoanContractId} for loan application {LoanApplicationId}",
                existsContract.Id,
                existsContract.LoanApplicationId);
            return ResolveExistingContract(command, existsContract);
        }
        
        var loanApplication =
            await _loanApplicationRepository.GetByIdAsync(
                command.LoanApplicationId,
                cancellationToken);

        if (loanApplication is null)
        {
            _logger.LogDebug(
                "Loan contract creation skipped: " +
                "loan application {LoanApplicationId} was not found",
                command.LoanApplicationId);

            return Result<Guid>.Failed(
                NotFoundErrors.LoanApplicationNotFound);
        }

        var createContractResult =
            LoanContract.CreateFromApprovedApplication(
                loanApplication,
                command.StartDate);

        if (createContractResult.IsFailed)
        {
            _logger.LogDebug(
                "Loan contract creation rejected by domain rules. " +
                "LoanApplicationId: {LoanApplicationId}. " +
                "ApplicationStatus: {ApplicationStatus}. " +
                "ErrorCode: {ErrorCode}",
                loanApplication.Id,
                loanApplication.Status,
                createContractResult.Error!.Code);

            return Result<Guid>.Failed(createContractResult.Error!);
        }

        var loanContract = createContractResult.Value!;

        var markApplicationResult =
            loanApplication.MarkContractCreated(); // TODO переделать на доменные события и Outbox

        if (markApplicationResult.IsFailed)
        {
            // Создание договора уже прошло доменную проверку.
            // Отказ перехода той же заявки в текущем сценарии аномален.
            _logger.LogError(
                "Loan contract creation could not complete: application " +
                "state transition failed after the contract factory succeeded. " +
                "LoanApplicationId: {LoanApplicationId}. " +
                "AttemptedLoanContractId: {LoanContractId}. " +
                "ApplicationStatus: {ApplicationStatus}. " +
                "ErrorCode: {ErrorCode}",
                loanApplication.Id,
                loanContract.Id,
                loanApplication.Status,
                markApplicationResult.Error!.Code);

            return Result<Guid>.Failed(markApplicationResult.Error!);
        }

        await _loanContractRepository.AddAsync(
            loanContract,
            cancellationToken);

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsSuccess)
        {
            _logger.LogInformation(
                "Loan contract {LoanContractId} created and persisted " +
                "for loan application {LoanApplicationId}. " +
                "ContractStatus: {ContractStatus}. " +
                "ApplicationStatus: {ApplicationStatus}",
                loanContract.Id,
                loanApplication.Id,
                loanContract.Status,
                loanApplication.Status);
            return Result<Guid>.Success(loanContract.Id);
        }
        
        var saveError = saveResult.Error!;
        if (!IsRecoverableCreationConflict(saveResult.Error))
        {
            LogSaveFailure(
                nameof(CreateFromApplicationAsync),
                loanContract.Id,
                saveError,
                loanApplication.Id);
            return Result<Guid>.Failed(saveResult.Error);
        }
        
        _logger.LogDebug(
            "Recoverable loan contract creation conflict detected. " +
            "LoanApplicationId: {LoanApplicationId}. " +
            "AttemptedLoanContractId: {LoanContractId}. " +
            "ErrorCode: {ErrorCode}. " +
            "Attempting to resolve existing contract",
            command.LoanApplicationId,
            loanContract.Id,
            saveError.Code);

        // Обязательно новый DbContext.
        var concurrentContract =
            await _loanContractQueryRepository.GetByApplicationIdAsync(
                command.LoanApplicationId,
                cancellationToken);

        if (concurrentContract is null)
        {
            return Result<Guid>.Failed(saveResult.Error);
        }

        return ResolveExistingContract(
            command,
            concurrentContract);
    }

    public async Task<Result<Guid>> RegisterPaymentAsync(
        RegisterPaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        var existingPayment =
            await _paymentQueryRepository.GetByIdempotencyKeyAsync(
                command.LoanContractId,
                command.IdempotencyKey,
                cancellationToken);

        if (existingPayment is not null)
        {
            return ResolveExistingPayment(
                command,
                existingPayment,
                replaySource: "InitialLookup");
        }

        var loanContract =
            await _loanContractRepository.GetByIdAsync(
                command.LoanContractId,
                cancellationToken);

        if (loanContract is null)
        {
            _logger.LogDebug(
                "Payment registration skipped: " +
                "loan contract {LoanContractId} was not found",
                command.LoanContractId);

            return Result<Guid>.Failed(
                NotFoundErrors.LoanContractNotFound);
        }
        // Платёж мог сохраниться другим запросом между первоначальным
        // поиском по ключу и загрузкой договора.
        // Проверяем повтор до проверок остатка и статуса.
        var existingPaymentInAggregate = loanContract.Payments.FirstOrDefault(x => x.IdempotencyKey == command.IdempotencyKey);
        if (existingPaymentInAggregate is not null)
        {
            return ResolveExistingPayment(command, existingPaymentInAggregate,"AggregateLookup");
        }
        var registerResult = loanContract.RegisterPayment(
            command.EffectiveDate,
            command.Amount,
            _clock.UtcNow,
            command.IdempotencyKey);

        if (registerResult.IsFailed)
        {
            _logger.LogDebug(
                "Payment registration rejected by domain rules. " +
                "LoanContractId: {LoanContractId}. " +
                "ContractStatus: {ContractStatus}. " +
                "ErrorCode: {ErrorCode}",
                loanContract.Id,
                loanContract.Status,
                registerResult.Error!.Code);

            return registerResult;
        }

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsSuccess)
        {
            _logger.LogInformation(
                "Payment {PaymentId} registered and persisted " +
                "for loan contract {LoanContractId}. " +
                "ContractVersion: {ContractVersion}",
                registerResult.Value,
                loanContract.Id,
                loanContract.Version);

            return Result<Guid>.Success(registerResult.Value);
        }

        var saveError = saveResult.Error!;

        if (!IsRecoverablePaymentConflict(saveError))
        {
            // Невозможность восстановить идемпотентный повтор
            // сама по себе не означает инфраструктурную аварию.
            // Уровень определяется типом ошибки.
            LogSaveFailure(
                nameof(RegisterPaymentAsync),
                loanContract.Id,
                saveError);

            return Result<Guid>.Failed(saveError);
        }

        // До выяснения результата не пишем Warning:
        // конфликт может оказаться нормальным идемпотентным повтором.
        _logger.LogDebug(
            "Payment persistence conflict detected for loan contract " +
            "{LoanContractId}. Checking for an already persisted payment. " +
            "ErrorCode: {ErrorCode}",
            loanContract.Id,
            saveError.Code);

        /*
         * Повторное чтение выполняется через query-репозиторий,
         * использующий новый DbContext.
         *
         * Write-контекст после неудачного SaveChanges всё ещё содержит
         * несохранённый Payment и изменённый LoanContract.
         * Повторно сохранять этот контекст здесь нельзя.
         */
        var concurrentPayment =
            await _paymentQueryRepository.GetByIdempotencyKeyAsync(
                command.LoanContractId,
                command.IdempotencyKey,
                cancellationToken);

        if (concurrentPayment is null)
        {
            if (saveError.Code ==
                PaymentErrors.IdempotencyKeyAlreadyExists.Code)
            {
                // Уникальный индекс сообщил о дубликате, но отдельное
                // чтение его не нашло. Это требует диагностики.
                _logger.LogError(
                    "Payment recovery failed: persistence reported " +
                    "a duplicate idempotency key, but no matching " +
                    "persisted payment was found. " +
                    "LoanContractId: {LoanContractId}. " +
                    "ErrorCode: {ErrorCode}",
                    loanContract.Id,
                    saveError.Code);
            }
            else
            {
                // Конфликт версии мог быть вызван другой операцией.
                // Отсутствие платежа с нашим ключом здесь не аномалия.
                _logger.LogWarning(
                    "Payment registration could not be recovered " +
                    "as an idempotent replay after a concurrency conflict. " +
                    "LoanContractId: {LoanContractId}. " +
                    "ErrorCode: {ErrorCode}",
                    loanContract.Id,
                    saveError.Code);
            }

            return Result<Guid>.Failed(saveError);
        }

        return ResolveExistingPayment(
            command,
            concurrentPayment,
            replaySource: "ConflictRecovery");
    }

    public async Task<Result<decimal>> GetDebtAsync(
        GetDebtQuery query,
        CancellationToken cancellationToken = default)
    {
        var loanContract =
            await _loanContractRepository.GetByIdAsync(
                query.LoanContractId,
                cancellationToken);

        if (loanContract is null)
        {
            _logger.LogDebug(
                "Debt calculation skipped: " +
                "loan contract {LoanContractId} was not found",
                query.LoanContractId);

            return Result<decimal>.Failed(
                NotFoundErrors.LoanContractNotFound);
        }

        var debtResult = loanContract.DebtOn(query.OnDate);

        if (debtResult.IsFailed)
        {
            _logger.LogDebug(
                "Debt calculation rejected by domain rules " +
                "for loan contract {LoanContractId}. " +
                "ErrorCode: {ErrorCode}",
                loanContract.Id,
                debtResult.Error!.Code);
        }

        return debtResult;
    }

    public async Task<Result> CloseContractAsync(
        CloseLoanContractCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanContract =
            await _loanContractRepository.GetByIdAsync(
                command.LoanContractId,
                cancellationToken);

        if (loanContract is null)
        {
            _logger.LogDebug(
                "Loan contract closure skipped: " +
                "contract {LoanContractId} was not found",
                command.LoanContractId);

            return Result.Failed(
                NotFoundErrors.LoanContractNotFound);
        }

        var result =
            loanContract.CloseLoanContract(_clock.UtcNow);

        if (result.IsFailed)
        {
            _logger.LogDebug(
                "Loan contract {LoanContractId} closure rejected " +
                "by domain rules. ContractStatus: {ContractStatus}. " +
                "ErrorCode: {ErrorCode}",
                loanContract.Id,
                loanContract.Status,
                result.Error!.Code);

            return result;
        }

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailed)
        {
            LogSaveFailure(
                nameof(CloseContractAsync),
                loanContract.Id,
                saveResult.Error!);

            return Result.Failed(saveResult.Error!);
        }

        _logger.LogInformation(
            "Loan contract {LoanContractId} closed and persisted. " +
            "Version: {Version}",
            loanContract.Id,
            loanContract.Version);

        return Result.Success();
    }

    public async Task<Result<PagedResult<LoanContractListItemDto>>> GetLoanContractsAsync(
            GetAllLoanContractsQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0 ||
            query.PageNumber > PaginationLimits.MaxPageNumber)
        {
            _logger.LogDebug(
                "Loan contract list request rejected: invalid " +
                "PageNumber {PageNumber}. ErrorCode: {ErrorCode}",
                query.PageNumber,
                PagedResultErrors.InvalidPageNumber.Code);

            return Result<PagedResult<LoanContractListItemDto>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 ||
            query.PageSize > PaginationLimits.MaxPageSize)
        {
            _logger.LogDebug(
                "Loan contract list request rejected: invalid " +
                "PageSize {PageSize}. ErrorCode: {ErrorCode}",
                query.PageSize,
                PagedResultErrors.InvalidPageSize.Code);

            return Result<PagedResult<LoanContractListItemDto>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount =
            await _loanContractRepository.GetCountAsync(cancellationToken);

        var loanContracts =
            await _loanContractRepository.GetPageAsync(
                pageNumber: query.PageNumber,
                pageSize: query.PageSize,
                cancellationToken: cancellationToken);

        var items = loanContracts
            .Select(contract => contract.ToListItemDto())
            .ToList();

        return Result<PagedResult<LoanContractListItemDto>>.Success(
            new PagedResult<LoanContractListItemDto>(
                items,
                PageNumber: query.PageNumber,
                PageSize: query.PageSize,
                TotalCount: totalCount));
    }

    public async Task<Result<LoanContractDetailDto>> GetLoanContractByIdAsync(
            GetLoanContractByIdQuery query,
            CancellationToken cancellationToken = default)
    {
        var loanContract =
            await _loanContractRepository.GetByIdAsync(
                query.LoanContractId,
                cancellationToken);

        if (loanContract is null)
        {
            _logger.LogDebug(
                "Loan contract {LoanContractId} was not found " +
                "when requesting details",
                query.LoanContractId);

            return Result<LoanContractDetailDto>.Failed(
                NotFoundErrors.LoanContractNotFound);
        }

        return Result<LoanContractDetailDto>.Success(
            loanContract.ToDetailDto());
    }

    private Result<Guid> ResolveExistingPayment(
        RegisterPaymentCommand command,
        Payment existingPayment,
        string replaySource)
    {
        if (!IsSamePayload(command, existingPayment))
        {
            _logger.LogWarning(
                "Payment registration rejected: idempotency payload conflict. " +
                "LoanContractId: {LoanContractId}. " +
                "ExistingPaymentId: {PaymentId}. " +
                "ReplaySource: {ReplaySource}. " +
                "ErrorCode: {ErrorCode}",
                command.LoanContractId,
                existingPayment.Id,
                replaySource,
                PaymentErrors.PaymentIdempotencyPayloadConflict.Code);

            return Result<Guid>.Failed(
                PaymentErrors.PaymentIdempotencyPayloadConflict);
        }

        // Это возврат существующего результата, а не новый платёж.
        _logger.LogDebug(
            "Idempotent payment replay resolved: returning persisted " +
            "payment {PaymentId} for loan contract {LoanContractId}. " +
            "ReplaySource: {ReplaySource}",
            existingPayment.Id,
            command.LoanContractId,
            replaySource);

        return Result<Guid>.Success(existingPayment.Id);
    }

    private void LogSaveFailure(
        string operation,
        Guid loanContractId,
        AppError error,
        Guid? loanApplicationId = null)
    {
        // В текущем UnitOfWork конфликты сохранения ожидаемы.
        // Другие типы ошибки сохранения требуют отдельного внимания.
        var logLevel = error.Type == ErrorType.Conflict
            ? LogLevel.Warning
            : LogLevel.Error;

        _logger.Log(
            logLevel,
            "Loan contract operation {Operation} was not persisted. " +
            "LoanContractId: {LoanContractId}. " +
            "LoanApplicationId: {LoanApplicationId}. " +
            "ErrorCode: {ErrorCode}. ErrorType: {ErrorType}",
            operation,
            loanContractId,
            loanApplicationId,
            error.Code,
            error.Type);
    }

    private static bool IsRecoverablePaymentConflict(AppError? error)
    {
        if (error is null)
        {
            return false;
        }

        return error.Code ==
               PaymentErrors.IdempotencyKeyAlreadyExists.Code
               || error.Code ==
               LoanErrors.LoanContractConcurrencyConflict.Code;
    }

    private static bool IsSamePayload(
        RegisterPaymentCommand command,
        Payment existingPayment)
    {
        return command.EffectiveDate == existingPayment.EffectiveDate
               && command.Amount == existingPayment.Amount;
    }
    
    private Result<Guid> ResolveExistingContract(
        CreateLoanContractCommand command,
        LoanContractCreationSnapshot existing)
    {
        if (existing.StartDate != command.StartDate)
        {
            _logger.LogWarning(
                "Loan contract creation rejected: contract already exists " +
                "for loan application {LoanApplicationId} with different StartDate. " +
                "ExistingContractId: {LoanContractId}. " +
                "ExistingStartDate: {ExistingStartDate}. " +
                "RequestedStartDate: {RequestedStartDate}. " +
                "ErrorCode: {ErrorCode}",
                existing.LoanApplicationId,
                existing.Id,
                existing.StartDate,
                command.StartDate,
                LoanErrors.LoanContractCreationPayloadConflict.Code);

            return Result<Guid>.Failed(
                LoanErrors.LoanContractCreationPayloadConflict);
        }

        _logger.LogDebug(
            "Idempotent loan contract creation replay: returning existing " +
            "loan contract {LoanContractId} for loan application {LoanApplicationId}",
            existing.Id,
            existing.LoanApplicationId);

        return Result<Guid>.Success(existing.Id);
    }
    
    private static bool IsRecoverableCreationConflict(AppError error)
    {
        return error.Code == LoanErrors.LoanContractAlreadyExists.Code
               || error.Code ==
               LoanApplicationErrors.LoanApplicationConcurrencyConflict.Code;
    }
}