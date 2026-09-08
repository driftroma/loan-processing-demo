using LoanProcessing.Api.Contracts.Common;
using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Extensions;
using LoanProcessing.Api.Mappers;
using LoanProcessing.Api.Responses;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Api.Controllers;

[ApiController]
[Route("api/loan-applications")]
public class LoanApplicationsController : ControllerBase
{
    private readonly ILoanApplicationHandler _loanApplicationHandler;

    public LoanApplicationsController(ILoanApplicationHandler loanApplicationHandler)
    {
        _loanApplicationHandler = loanApplicationHandler;
    }
    
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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
            request.IdempotencyKey);

        var result = await _loanApplicationHandler.CreateAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error!);
        }

        var response = new CreateLoanApplicationResponse(result.Value);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value },
            response);
    }
    
   
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LoanApplicationDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetLoanApplicationByIdQuery(id);

        var result = await _loanApplicationHandler.GetLoanApplicationByIdAsync(query,cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error!);
        }
        var loanApplication = result.Value!;
        
        return Ok(loanApplication.ToResponse());
    }
    
   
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
            return this.ToProblemDetailsResult(loanApplicationsResult.Error!);
        }
        
        var response = loanApplicationsResult.Value!
            .ToPagedResponse(x => x.ToResponse());
        
        return Ok(response);
    }
    
   
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit([FromRoute] Guid id,
        CancellationToken cancellationToken
    )
    {
        var command = new SubmitLoanApplicationCommand(
            id);

        var result = await _loanApplicationHandler.SubmitAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error!);
        }
        
        return NoContent();
    }
    
  
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(
        [FromRoute] Guid id,
        CancellationToken cancellationToken
    )
    {
        var command = new ApproveLoanApplicationCommand(
            id);

        var result = await _loanApplicationHandler.ApproveAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error!);
        }
        
        return NoContent();
    }
    
    
    [HttpPost("{id:guid}/reject")]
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
            request.RejectReason);

        var result = await _loanApplicationHandler.RejectAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error!);
        }
        
        return NoContent();
    }
    
}