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

    public async Task<Result<Guid>> CreateAsync(
        CreateLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var createResult = LoanApplication.Create(command.BorrowerId,
            command.TermMonths, command.RequestedAmount, command.CreatedAt);
        if (createResult.IsFailed)
        {
            return Result<Guid>.Failed(createResult.Message);
        }

        var loanApplication = createResult.Value!;
        await _loanApplicationRepository.AddAsync(loanApplication, cancellationToken);
        await  _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Success(loanApplication.Id);
    }

    public async Task<Result> SubmitAsync(
        SubmitLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFoundError);
        }

        var result = loanApplication.Submit(command.SubmittedAt);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> RejectAsync(
        RejectLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFoundError);
        }

        var result = loanApplication.Reject(command.RejectedAt,command.Reason);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ApproveAsync(
        ApproveLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Approve(command.ApprovedAt);
        if(result.IsFailed){
            return result;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    
    public async Task<Result<LoanApplication>> GetLoanApplicationByIdAsync(
        GetLoanApplicationByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(query.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result<LoanApplication>.Failed(NotFoundErrors.LoanApplicationNotFoundError);
        }

        return  Result<LoanApplication>.Success(loanApplication);
    }
    
    public async Task<Result<PagedResult<LoanApplication>>> GetLoanApplicationsAsync(
        GetAllLoanApplicationsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0)
        {
            return Result<PagedResult<LoanApplication>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 || query.PageSize > 100)
        {
            return Result<PagedResult<LoanApplication>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount  = await _loanApplicationRepository.CountAsync(cancellationToken);
        var loanApplications = await _loanApplicationRepository.GetPageAsync(
            query.PageNumber, query.PageSize, cancellationToken);

        return Result<PagedResult<LoanApplication>>.Success(new PagedResult<LoanApplication>(
            loanApplications,
            PageNumber: query.PageNumber,
            PageSize: query.PageSize,
            TotalCount: totalCount));

    }
}