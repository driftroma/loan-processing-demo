using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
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

    public async Task<Result<Guid>> CreateFromApplicationAsync(CreateLoanContractCommand command)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId);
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
        await _loanContractRepository.AddAsync(loanContract);
        await _unitOfWork.SaveChangesAsync();
        return Result<Guid>.Success(loanContract.Id);
    }

    public async Task<Result> RegisterPaymentAsync(RegisterPaymentCommand command)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(command.LoanContractId);
        if (loanContract is null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
        var result = loanContract.RegisterPayment(command.PaymentDate,command.Amount);
        if (result.IsFailed)
        {
            return result;
        }
        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result<decimal>> GetDebtAsync(GetDebtQuery query)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(query.LoanContractId);
        if (loanContract is null)
        {
            return Result<decimal>.Failed(NotFoundErrors.LoanContractNotFound);
        }

        return loanContract.DebtOn(query.OnDate);
    }

    public async Task<Result> CloseContractAsync(CloseLoanContractCommand command)
    {
        var loanContract = await _loanContractRepository.GetByIdAsync(command.LoanContractId);
        if (loanContract == null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
       
        var result = loanContract.CloseLoanContract(command.CloseDate);
        if (result.IsFailed)
        {
            return result;
        }
        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }
}