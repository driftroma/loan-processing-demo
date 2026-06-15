using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Bootstrap.Contracts.Common;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Bootstrap.Extension;
using LoanProcessing.Bootstrap.Mappers;
using LoanProcessing.Bootstrap.Responses;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Bootstrap.Controllers;

[ApiController]
[Route("api/loan-applications")]
public class LoanApplicationsController : ControllerBase
{
    private readonly ILoanApplicationHandler _loanApplicationHandler;

    public LoanApplicationsController(ILoanApplicationHandler loanApplicationHandler)
    {
        _loanApplicationHandler = loanApplicationHandler;
    }
    
    /// <summary>
    /// Create
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpPost]
    [ProducesResponseType(typeof(CreateLoanApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        CreateLoanApplicationRequest request,
        CancellationToken cancellationToken
        )
    {
        var command = new CreateLoanApplicationCommand(
            request.BorrowerId,
            request.TermMonths,
            request.RequestedAmount,
            request.CreatedAt);

        var result = await _loanApplicationHandler.CreateAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToActionResult(result.Error!);
        }

        var response = new CreateLoanApplicationResponse(result.Value);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value },
            response);
    }
    
    /// <summary>
    /// Get
    /// </summary>
    /// <param name="id"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LoanApplicationListItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetLoanApplicationByIdQuery(id);

        var result = await _loanApplicationHandler.GetLoanApplicationByIdAsync(query,cancellationToken);

        if (result.IsFailed)
        {
            return this.ToActionResult(result.Error!);
        }
        var loanApplication = result.Value!;
        var response = new LoanApplicationListItemResponse(
            Id: loanApplication.Id,
            BorrowerId: loanApplication.BorrowerId,
            TermMonths: loanApplication.TermMonths,
            RequestedAmount: loanApplication.RequestedAmount,
            CreatedAt: loanApplication.CreatedAt,

            SubmittedAt: loanApplication.SubmittedAt,
            ApprovedAt: loanApplication.ApprovedAt,
            RejectedAt: loanApplication.RejectedAt,
            RejectionReason: loanApplication.RejectionReason,
            Status: (LoanApplicationStatusDtoEnum)loanApplication.Status
            );
            

        return Ok(response);
    }
    
    /// <summary>
    /// GetAll
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<LoanApplicationListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationRequest request,
        CancellationToken cancellationToken)
    {
        var query = new GetAllLoanApplicationsQuery(request.PageNumber, request.PageSize);

        var loanApplicationsResult = await _loanApplicationHandler.GetLoanApplicationsAsync(query, cancellationToken);

        if (loanApplicationsResult.IsFailed)
        {
            return this.ToActionResult(loanApplicationsResult.Error!);
        }

        var loanApplications = loanApplicationsResult.Value!;
        var response = loanApplications.ToPagedResponse(application =>
            new LoanApplicationListItemResponse(
                application.Id,
                application.BorrowerId,
                application.TermMonths,
                application.RequestedAmount,
                application.CreatedAt,
                application.SubmittedAt,
                application.ApprovedAt,
                application.RejectedAt,
                application.RejectionReason,
                (LoanApplicationStatusDtoEnum)application.Status));
        
        return Ok(response);
    }
    
    /// <summary>
    /// Submit
    /// </summary>
    /// <param name="id"></param>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpPost("{id}/submit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit([FromRoute] Guid id,
        SubmitLoanApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new SubmitLoanApplicationCommand(
            id,
            request.SubmitDate);

        var result = await _loanApplicationHandler.SubmitAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToActionResult(result.Error!);
        }
        
        return NoContent();
    }
    
   /// <summary>
   /// Approve
   /// </summary>
   /// <param name="id"></param>
   /// <param name="request"></param>
   /// <param name="cancellationToken"></param>
   /// <returns></returns>
    [HttpPost("{id}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(
        [FromRoute] Guid id,
        ApproveLoanApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new ApproveLoanApplicationCommand(
            id,
            request.ApproveDate);

        var result = await _loanApplicationHandler.ApproveAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToActionResult(result.Error!);
        }
        
        return NoContent();
    }
    
    /// <summary>
    /// Reject
    /// </summary>
    /// <param name="id"></param>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpPost("{id}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        [FromRoute] Guid id,
        RejectLoanApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        var command = new RejectLoanApplicationCommand(
            id,
            request.RejectDate,
            request.RejectReason);

        var result = await _loanApplicationHandler.RejectAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToActionResult(result.Error!);
        }
        
        return NoContent();
    }
    
}