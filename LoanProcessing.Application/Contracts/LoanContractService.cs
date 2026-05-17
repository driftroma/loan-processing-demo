using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Contracts;

public class LoanContractService : ILoanContractService
{
    private readonly ILoanContractRepository _loanContractRepository;
    private readonly ILoanApplicationRepository  _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LoanContractService(ILoanContractRepository loanContractRepository, IUnitOfWork unitOfWork, ILoanApplicationRepository loanApplicationRepository)
    {
        _loanContractRepository = loanContractRepository;
        _unitOfWork = unitOfWork;
        _loanApplicationRepository = loanApplicationRepository;
    }

    public async Task<Result<Guid>> CreateFromApplicationAsync(CreateLoanContractCommand command)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId);
        if (loanApplication == null)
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
        var loanContract = await _loanContractRepository.GetById(command.LoanContractId);
        if (loanContract == null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
        var result = loanContract.RegisterPayment(command.PaymentDate,command.Amount);
        if (result.IsFailed)
        {
            return Result.Failed(result.Message);
        }
        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result<decimal>> GetDebtAsync(GetDebtQuery query)
    {
        var loanContract = await _loanContractRepository.GetById(query.LoanContractId);
        if (loanContract == null)
        {
            return Result<decimal>.Failed(NotFoundErrors.LoanContractNotFound);
        }
        
        var debtOnResult = loanContract.DebtOn(query.OnDate);
        if (debtOnResult.IsFailed)
        {
            return Result<decimal>.Failed(debtOnResult.Message);
        }

        return Result<decimal>.Success(debtOnResult.Value);
    }

    public async Task<Result> CloseContractAsync(CloseContractCommand command)
    {
        var loanContract = await _loanContractRepository.GetById(command.LoanContractId);
        if (loanContract == null)
        {
            return Result.Failed(NotFoundErrors.LoanContractNotFound);
        }
       
        var result = loanContract.CloseLoanContract(command.CloseDate);
        if (result.IsFailed)
        {
            return Result.Failed(result.Message);
        }
        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }
}