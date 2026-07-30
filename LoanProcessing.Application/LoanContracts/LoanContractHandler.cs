using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts.Dtos;
using LoanProcessing.Application.LoanContracts.Mappers;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.LoanContracts;

public class LoanContractHandler : ILoanContractHandler
{
    private readonly ILoanContractRepository _loanContractRepository;
    private readonly ILoanApplicationRepository  _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public LoanContractHandler(
        ILoanContractRepository loanContractRepository,
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork
        , IClock clock)
    {
        _loanContractRepository = loanContractRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<Guid>> CreateFromApplicationAsync(
        CreateLoanContractCommand command,
        CancellationToken cancellationToken = default)
    {
        var duplicateContractResult = await EnsureContractDoesNotExist(command.LoanApplicationId, cancellationToken);
        if (duplicateContractResult.IsFailed)
        {
            return Result<Guid>.Failed(duplicateContractResult.Error);
        }
       
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result<Guid>.Failed(NotFoundErrors.LoanApplicationNotFound);
        }
        var createContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication,command.StartDate);
        if (createContractResult.IsFailed)
        {
            return Result<Guid>.Failed(createContractResult.Error);
        }
        var loanContract = createContractResult.Value!;
        var markApplicationResult = loanApplication.MarkContractCreated();
        if (markApplicationResult.IsFailed)
        {
            return Result<Guid>.Failed(markApplicationResult.Error!);
        }
        await _loanContractRepository.AddAsync(loanContract, cancellationToken);
        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result<Guid>.Failed(saveResult.Error!);
        }
        return Result<Guid>.Success(loanContract.Id);
    }
    private async Task<Result> EnsureContractDoesNotExist(
        Guid loanApplicationId,
        CancellationToken token)
    {
        var loanContract = await _loanContractRepository.GetByLoanApplicationIdAsync(loanApplicationId, cancellationToken: token);
        if (loanContract is not null)
        {
            return Result.Failed(LoanErrors.LoanContractAlreadyExists);
        }
        return Result.Success();

    }

    public async Task<Result> RegisterPaymentAsync(
        RegisterPaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(command.LoanContractId, cancellationToken);
        if (loanContract is null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
        var result = loanContract.RegisterPayment(
            command.EffectiveDate,
            command.Amount,
            _clock.UtcNow);
        if (result.IsFailed)
        {
            return result;
        }
        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result.Failed(saveResult.Error!);
        }
        return Result.Success();
    }

    public async Task<Result<decimal>> GetDebtAsync(
        GetDebtQuery query,
        CancellationToken cancellationToken = default)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(query.LoanContractId, cancellationToken);
        if (loanContract is null)
        {
            return Result<decimal>.Failed(NotFoundErrors.LoanContractNotFound);
        }

        return loanContract.DebtOn(query.OnDate);
    }

    public async Task<Result> CloseContractAsync(
        CloseLoanContractCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(command.LoanContractId, cancellationToken);
        if (loanContract == null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
       
        var result = loanContract.CloseLoanContract(_clock.UtcNow);
        if (result.IsFailed)
        {
            return result;
        }
        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result.Failed(saveResult.Error!);
        }
        return Result.Success();
    }
    
    public async Task<Result<PagedResult<LoanContractListItemDto>>> GetLoanContractsAsync(
        GetAllLoanContractsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0)
        {
            return Result<PagedResult<LoanContractListItemDto>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 || query.PageSize > 100)
        {
            return Result<PagedResult<LoanContractListItemDto>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount = await _loanContractRepository.GetCountAsync(cancellationToken);
        var loanContracts = await _loanContractRepository.GetPageAsync(
            pageNumber:query.PageNumber,pageSize:query.PageSize, cancellationToken);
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
        var loanContract = await _loanContractRepository.GetByIdAsync(
            query.LoanContractId,
            cancellationToken);
        if (loanContract == null)
        {
            return Result<LoanContractDetailDto>.Failed(NotFoundErrors.LoanContractNotFound);
        }
        return Result<LoanContractDetailDto>.Success(loanContract.ToDetailDto());
    }
}