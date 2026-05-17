using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Applications;

public class LoanApplicationService : ILoanApplicationService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LoanApplicationService(ILoanApplicationRepository loanApplicationRepository, IUnitOfWork unitOfWork)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> CreateAsync(CreateLoanApplicationCommand command)
    {
        var loanApplication = LoanApplication.Create(command.BorrowerId,
            command.TermMonths, command.RequestedAmount, command.CreatedAt);
        await _loanApplicationRepository.AddAsync(loanApplication);
        await  _unitOfWork.SaveChangesAsync();
        return Result<Guid>.Success(loanApplication.Id);
    }

    public async Task<Result> SubmitAsync(SubmitLoanApplicationCommand command)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Submit(command.SubmittedAt);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> RejectAsync(RejectLoanApplicationCommand command)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Reject(command.RejectedAt,command.Reason);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> ApproveAsync(ApproveLoanApplicationCommand command)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Approve(command.ApprovedAt);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }
}