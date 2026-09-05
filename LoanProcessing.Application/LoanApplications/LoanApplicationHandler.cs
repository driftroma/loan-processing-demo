using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Mappers;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using Microsoft.Extensions.Logging;

namespace LoanProcessing.Application.LoanApplications;

public class LoanApplicationHandler : ILoanApplicationHandler
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ILogger<LoanApplicationHandler> _logger;

    public LoanApplicationHandler(
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork,
        IClock clock,
        ILogger<LoanApplicationHandler> logger)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var existingApplication =
            await _loanApplicationRepository.GetByIdempotencyKeyAsync(
                command.BorrowerId,
                command.IdempotencyKey,
                cancellationToken);

        if (existingApplication is not null)
        {
            if (!IsSameCreateRequest(existingApplication, command))
            {
                _logger.LogWarning(
                    "Loan application creation rejected: idempotency payload " +
                    "conflict for existing application {LoanApplicationId}. " +
                    "ErrorCode: {ErrorCode}",
                    existingApplication.Id,
                    LoanApplicationErrors.IdempotencyKeyPayloadConflict.Code);

                return Result<Guid>.Failed(
                    LoanApplicationErrors.IdempotencyKeyPayloadConflict);
            }

            _logger.LogDebug(
                "Idempotent creation replay: returning existing " +
                "loan application {LoanApplicationId}",
                existingApplication.Id);

            return Result<Guid>.Success(existingApplication.Id);
        }

        var createResult = LoanApplication.Create(
            command.BorrowerId,
            command.TermMonths,
            command.RequestedAmount,
            _clock.UtcNow,
            command.IdempotencyKey);

        if (createResult.IsFailed)
        {
            _logger.LogDebug(
                "Loan application creation rejected by domain validation. " +
                "ErrorCode: {ErrorCode}",
                createResult.Error!.Code);

            return Result<Guid>.Failed(createResult.Error!);
        }

        var loanApplication = createResult.Value!;

        await _loanApplicationRepository.AddAsync(
            loanApplication,
            cancellationToken);

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailed)
        {
            var saveError = saveResult.Error!;

            if (saveError.Code ==
                LoanApplicationErrors.IdempotencyKeyAlreadyExists.Code)
            {
                // Это может быть обычный конкурентный повтор.
                // До повторного чтения не считаем его ошибкой операции.
                _logger.LogDebug(
                    "Concurrent idempotent creation detected for attempted " +
                    "loan application {LoanApplicationId}. " +
                    "Looking up the persisted application",
                    loanApplication.Id);

                var duplicateApplication =
                    await _loanApplicationRepository.GetByIdempotencyKeyAsync(
                        command.BorrowerId,
                        command.IdempotencyKey,
                        cancellationToken);

                if (duplicateApplication is null)
                {
                    _logger.LogError(
                        "Loan application creation recovery failed: " +
                        "persistence reported a duplicate idempotency key, " +
                        "but the persisted application was not found. " +
                        "Attempted application: {LoanApplicationId}. " +
                        "PersistenceErrorCode: {PersistenceErrorCode}",
                        loanApplication.Id,
                        saveError.Code);

                    // Сохранён результат исходной реализации.
                    return Result<Guid>.Failed(
                        LoanApplicationErrors.IdempotencyKeyPayloadConflict);
                }

                if (!IsSameCreateRequest(duplicateApplication, command))
                {
                    _logger.LogWarning(
                        "Concurrent loan application creation rejected: " +
                        "idempotency payload conflict for persisted " +
                        "application {LoanApplicationId}. " +
                        "ErrorCode: {ErrorCode}",
                        duplicateApplication.Id,
                        LoanApplicationErrors.IdempotencyKeyPayloadConflict.Code);

                    return Result<Guid>.Failed(
                        LoanApplicationErrors.IdempotencyKeyPayloadConflict);
                }

                _logger.LogDebug(
                    "Concurrent idempotent creation recovered: returning " +
                    "persisted loan application {LoanApplicationId}",
                    duplicateApplication.Id);

                return Result<Guid>.Success(duplicateApplication.Id);
            }

            LogSaveFailure(
                nameof(CreateAsync),
                loanApplication.Id,
                saveError);

            return Result<Guid>.Failed(saveError);
        }

        _logger.LogInformation(
            "Loan application {LoanApplicationId} created and persisted. " +
            "Status: {Status}",
            loanApplication.Id,
            loanApplication.Status);

        return Result<Guid>.Success(loanApplication.Id);
    }

    public async Task<Result> SubmitAsync(
        SubmitLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication =
            await _loanApplicationRepository.GetByIdAsync(
                command.LoanApplicationId,
                cancellationToken);

        if (loanApplication is null)
        {
            _logger.LogDebug(
                "Loan application submission skipped: " +
                "application {LoanApplicationId} was not found",
                command.LoanApplicationId);

            return Result.Failed(
                NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Submit(_clock.UtcNow);

        if (result.IsFailed)
        {
            _logger.LogDebug(
                "Loan application {LoanApplicationId} submission rejected " +
                "by domain rules. Status: {Status}. ErrorCode: {ErrorCode}",
                loanApplication.Id,
                loanApplication.Status,
                result.Error!.Code);

            return result;
        }

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailed)
        {
            LogSaveFailure(
                nameof(SubmitAsync),
                loanApplication.Id,
                saveResult.Error!);

            return Result.Failed(saveResult.Error!);
        }

        _logger.LogInformation(
            "Loan application {LoanApplicationId} submitted and persisted. " +
            "Version: {Version}",
            loanApplication.Id,
            loanApplication.Version);

        return Result.Success();
    }

    public async Task<Result> RejectAsync(
        RejectLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication =
            await _loanApplicationRepository.GetByIdAsync(
                command.LoanApplicationId,
                cancellationToken);

        if (loanApplication is null)
        {
            _logger.LogDebug(
                "Loan application rejection skipped: " +
                "application {LoanApplicationId} was not found",
                command.LoanApplicationId);

            return Result.Failed(
                NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Reject(
            _clock.UtcNow,
            command.Reason);

        if (result.IsFailed)
        {
            _logger.LogDebug(
                "Loan application {LoanApplicationId} rejection was not " +
                "allowed by domain rules. Status: {Status}. " +
                "ErrorCode: {ErrorCode}",
                loanApplication.Id,
                loanApplication.Status,
                result.Error!.Code);

            return result;
        }

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailed)
        {
            LogSaveFailure(
                nameof(RejectAsync),
                loanApplication.Id,
                saveResult.Error!);

            return Result.Failed(saveResult.Error!);
        }

        // Причина отклонения может содержать чувствительные данные.
        _logger.LogInformation(
            "Loan application {LoanApplicationId} rejected and persisted. " +
            "Version: {Version}",
            loanApplication.Id,
            loanApplication.Version);

        return Result.Success();
    }

    public async Task<Result> ApproveAsync(
        ApproveLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication =
            await _loanApplicationRepository.GetByIdAsync(
                command.LoanApplicationId,
                cancellationToken);

        if (loanApplication is null)
        {
            _logger.LogDebug(
                "Loan application approval skipped: " +
                "application {LoanApplicationId} was not found",
                command.LoanApplicationId);

            return Result.Failed(
                NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Approve(_clock.UtcNow);

        if (result.IsFailed)
        {
            _logger.LogDebug(
                "Loan application {LoanApplicationId} approval rejected " +
                "by domain rules. Status: {Status}. ErrorCode: {ErrorCode}",
                loanApplication.Id,
                loanApplication.Status,
                result.Error!.Code);

            return result;
        }

        var saveResult =
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailed)
        {
            LogSaveFailure(
                nameof(ApproveAsync),
                loanApplication.Id,
                saveResult.Error!);

            return Result.Failed(saveResult.Error!);
        }

        _logger.LogInformation(
            "Loan application {LoanApplicationId} approved and persisted. " +
            "Version: {Version}",
            loanApplication.Id,
            loanApplication.Version);

        return Result.Success();
    }

    public async Task<Result<LoanApplicationDetailDto>>
        GetLoanApplicationByIdAsync(
            GetLoanApplicationByIdQuery query,
            CancellationToken cancellationToken = default)
    {
        var loanApplication =
            await _loanApplicationRepository.GetByIdAsync(
                query.LoanApplicationId,
                cancellationToken);

        if (loanApplication is null)
        {
            _logger.LogDebug(
                "Loan application {LoanApplicationId} was not found " +
                "when requesting details",
                query.LoanApplicationId);

            return Result<LoanApplicationDetailDto>.Failed(
                NotFoundErrors.LoanApplicationNotFound);
        }

        return Result<LoanApplicationDetailDto>.Success(
            loanApplication.ToDetailDto());
    }

    public async Task<Result<PagedResult<LoanApplicationListItemDto>>>
        GetLoanApplicationsAsync(
            GetAllLoanApplicationsQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0 ||
            query.PageNumber > PaginationLimits.MaxPageNumber)
        {
            _logger.LogDebug(
                "Loan application list request rejected: invalid " +
                "PageNumber {PageNumber}. ErrorCode: {ErrorCode}",
                query.PageNumber,
                PagedResultErrors.InvalidPageNumber.Code);

            return Result<PagedResult<LoanApplicationListItemDto>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 ||
            query.PageSize > PaginationLimits.MaxPageSize)
        {
            _logger.LogDebug(
                "Loan application list request rejected: invalid " +
                "PageSize {PageSize}. ErrorCode: {ErrorCode}",
                query.PageSize,
                PagedResultErrors.InvalidPageSize.Code);

            return Result<PagedResult<LoanApplicationListItemDto>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount =
            await _loanApplicationRepository.CountAsync(cancellationToken);

        var loanApplications =
            await _loanApplicationRepository.GetPageAsync(
                query.PageNumber,
                query.PageSize,
                cancellationToken);

        var items = loanApplications
            .Select(application => application.ToListItemDto())
            .ToList();

        return Result<PagedResult<LoanApplicationListItemDto>>.Success(
            new PagedResult<LoanApplicationListItemDto>(
                items,
                PageNumber: query.PageNumber,
                PageSize: query.PageSize,
                TotalCount: totalCount));
    }

    private void LogSaveFailure(
        string operation,
        Guid loanApplicationId,
        AppError error)
    {
        // В текущем UnitOfWork конфликты сохранения ожидаемы.
        // Другие типы ошибки сохранения требуют отдельного внимания.
        var logLevel = error.Type == ErrorType.Conflict
            ? LogLevel.Warning
            : LogLevel.Error;

        _logger.Log(
            logLevel,
            "Loan application operation {Operation} was not persisted. " +
            "LoanApplicationId: {LoanApplicationId}. " +
            "ErrorCode: {ErrorCode}. ErrorType: {ErrorType}",
            operation,
            loanApplicationId,
            error.Code,
            error.Type);
    }

    private static bool IsSameCreateRequest(
        LoanApplication application,
        CreateLoanApplicationCommand command)
    {
        return application.BorrowerId == command.BorrowerId
               && application.TermMonths == command.TermMonths
               && application.RequestedAmount == command.RequestedAmount;
    }
}