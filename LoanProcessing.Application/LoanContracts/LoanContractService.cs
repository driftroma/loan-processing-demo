using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.LoanContracts;

public class LoanContractService : ILoanContractService
{
    private readonly ILoanContractRepository _loanContractRepository;
    private readonly ILoanApplicationRepository  _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LoanContractService(
        ILoanContractRepository loanContractRepository,
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork)
    {
        _loanContractRepository = loanContractRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> CreateFromApplicationAsync(
        CreateLoanContractCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result<Guid>.Failed(NotFoundErrors.LoanApplicationNotFound);
        }
        var createContractResult =  LoanContract.CreateFromApprovedApplication(loanApplication,command.StartDate);
        if (createContractResult.IsFailed)
        {
            return Result<Guid>.Failed(createContractResult.Message);
        }

        var loanContract = createContractResult.Value!;
        await _loanContractRepository.AddAsync(loanContract, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Success(loanContract.Id);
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
        var result = loanContract.RegisterPayment(command.PaymentDate,command.Amount);
        if (result.IsFailed)
        {
            return result;
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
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
       
        var result = loanContract.CloseLoanContract(command.CloseDate);
        if (result.IsFailed)
        {
            return result;
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    
    public async Task<Result<PagedResult<LoanContract>>> GetLoanContractsAsync(
        GetAllLoanContractsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0)
        {
            return Result<PagedResult<LoanContract>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 || query.PageSize > 100)
        {
            return Result<PagedResult<LoanContract>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount = await _loanContractRepository.GetCountAsync(cancellationToken);
        var loanContracts = await _loanContractRepository.GetPageAsync(
            pageNumber:query.PageNumber,pageSize:query.PageSize, cancellationToken);
        
        return Result<PagedResult<LoanContract>>.Success(
            new PagedResult<LoanContract>(
            loanContracts,
            PageNumber: query.PageNumber,
            PageSize: query.PageSize,
            TotalCount: totalCount));
    }

    public async Task<Result<LoanContract>> GetLoanContractByIdAsync(
        GetLoanContractByIdQuery query, 
        CancellationToken cancellationToken = default)
    {
        var contractResult = await _loanContractRepository.GetByIdAsync(
            query.LoanContractId,
            cancellationToken);
        if (contractResult == null)
        {
            return Result<LoanContract>.Failed(NotFoundErrors.LoanContractNotFound);
        }
        return Result<LoanContract>.Success(contractResult);
    }
}