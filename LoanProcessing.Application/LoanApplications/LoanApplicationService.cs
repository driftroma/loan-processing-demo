using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.LoanApplications;

public class LoanApplicationService : ILoanApplicationService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LoanApplicationService(
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> CreateAsync(CreateLoanApplicationCommand command)
    {
        var createResult = LoanApplication.Create(command.BorrowerId,
            command.TermMonths, command.RequestedAmount, command.CreatedAt);
        if (createResult.IsFailed)
        {
            return Result<Guid>.Failed(createResult.Message);
        }

        var loanApplication = createResult.Value!;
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
    
    public async Task<Result<LoanApplication>> GetLoanApplicationByIdAsync(GetLoanApplicationByIdQuery query)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(query.LoanApplicationId);
        if (loanApplication is null)
        {
            return Result<LoanApplication>.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        return  Result<LoanApplication>.Success(loanApplication);
    }
    
    public async Task<Result<PagedResult<LoanApplication>>> GetLoanApplicationsAsync(GetAllLoanApplicationsQuery query)
    {
        var totalCount  = await _loanApplicationRepository.CountAsync();
        var loanApplications = await _loanApplicationRepository.GetPageAsync(query.PageNumber, query.PageSize);
        if (!loanApplications.Any())
        {
            return Result<PagedResult<LoanApplication>>.Failed(NotFoundErrors.LoanApplicationsNotFound);
        }

        var pagedResult = new PagedResult<LoanApplication>(
            loanApplications,
            PageNumber: query.PageNumber,
            PageSize: query.PageSize,
            TotalCount: totalCount);
 
        return Result<PagedResult<LoanApplication>>.Success(pagedResult);
    }
}