using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Mappers;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.LoanApplications;

public class LoanApplicationHandler : ILoanApplicationHandler
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public LoanApplicationHandler(
        ILoanApplicationRepository loanApplicationRepository,
        IUnitOfWork unitOfWork, 
        IClock clock)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var existingApplication = await _loanApplicationRepository.GetByIdempotencyKeyAsync(
            command.BorrowerId,
            command.IdempotencyKey,
            cancellationToken);
        if (existingApplication is not null)
        {
            if (!IsSameCreateRequest(existingApplication, command))
            {
                return Result<Guid>.Failed(
                    LoanApplicationErrors.IdempotencyKeyPayloadConflict); 
            }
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
            return Result<Guid>.Failed(createResult.Error);
        }

        var loanApplication = createResult.Value!;
        await _loanApplicationRepository.AddAsync(loanApplication, cancellationToken);
        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            if (saveResult.Error!.Code ==
                LoanApplicationErrors.IdempotencyKeyAlreadyExists.Code)
            {
                var duplicateApplication =
                    await _loanApplicationRepository.GetByIdempotencyKeyAsync(
                        command.BorrowerId,
                        command.IdempotencyKey,
                        cancellationToken);

                if (duplicateApplication is not null &&
                    IsSameCreateRequest(duplicateApplication, command))
                {
                    return Result<Guid>.Success(duplicateApplication.Id);
                }

                return Result<Guid>.Failed(
                    LoanApplicationErrors.IdempotencyKeyPayloadConflict);
            }

            return Result<Guid>.Failed(saveResult.Error);
        }
        return Result<Guid>.Success(loanApplication.Id);
    }

    public async Task<Result> SubmitAsync(
        SubmitLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Submit(_clock.UtcNow);
        if(result.IsFailed){
            return result;
        }

        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result.Failed(saveResult.Error!);
        }
        return Result.Success();
    }

    public async Task<Result> RejectAsync(
        RejectLoanApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(command.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        var result = loanApplication.Reject(_clock.UtcNow,command.Reason);
        if(result.IsFailed){
            return result;
        }

        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result.Failed(saveResult.Error!);
        }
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

        var result = loanApplication.Approve(_clock.UtcNow);
        if(result.IsFailed){
            return result;
        }

        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailed)
        {
            return Result.Failed(saveResult.Error!);
        }
        return Result.Success();
    }
    
    public async Task<Result<LoanApplicationDetailDto>> GetLoanApplicationByIdAsync(
        GetLoanApplicationByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var loanApplication = await _loanApplicationRepository.GetByIdAsync(query.LoanApplicationId, cancellationToken);
        if (loanApplication is null)
        {
            return Result<LoanApplicationDetailDto>.Failed(NotFoundErrors.LoanApplicationNotFound);
        }

        return  Result<LoanApplicationDetailDto>.Success(loanApplication.ToDetailDto());
    }
    
    public async Task<Result<PagedResult<LoanApplicationListItemDto>>> GetLoanApplicationsAsync(
        GetAllLoanApplicationsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.PageNumber <= 0 || query.PageNumber > PaginationLimits.MaxPageNumber)
        {
            return Result<PagedResult<LoanApplicationListItemDto>>.Failed(
                PagedResultErrors.InvalidPageNumber);
        }

        if (query.PageSize <= 0 || query.PageSize > PaginationLimits.MaxPageSize)
        {
            return Result<PagedResult<LoanApplicationListItemDto>>.Failed(
                PagedResultErrors.InvalidPageSize);
        }

        var totalCount  = await _loanApplicationRepository.CountAsync(cancellationToken);
        var loanApplications = await _loanApplicationRepository.GetPageAsync(
            query.PageNumber, query.PageSize, cancellationToken);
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
    
    private static bool IsSameCreateRequest(
        LoanApplication application,
        CreateLoanApplicationCommand command)
    {
        return application.BorrowerId == command.BorrowerId
               && application.TermMonths == command.TermMonths
               && application.RequestedAmount == command.RequestedAmount;
    }
}