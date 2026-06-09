using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Bootstrap.Controllers;

[ApiController]
[Route("api/loan-applications")]
public class LoanApplicationsController : ControllerBase
{
    private readonly ILoanApplicationService _loanApplicationService;

    public LoanApplicationsController(ILoanApplicationService loanApplicationService)
    {
        _loanApplicationService = loanApplicationService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateLoanApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateLoanApplicationRequest request)
    {
        var command = new CreateLoanApplicationCommand(
            request.BorrowerId,
            request.TermMonths,
            request.RequestedAmount,
            request.CreatedAt);

        var result = await _loanApplicationService.CreateAsync(command);

        if (result.IsFailed)
        {
            return BadRequest(new
            {
                error = result.Message
            });
        }

        var response = new CreateLoanApplicationResponse(result.Value);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value },
            response);
    }
    
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetLoanApplicationByIdResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetLoanApplicationByIdQuery(id);

        var result = await _loanApplicationService.GetLoanApplicationByIdAsync(query);

        if (result.IsFailed)
        {
            return BadRequest(new
            {
                error = result.Message
            });
        }
        var loanApplication = result.Value!;
        var response = new GetLoanApplicationByIdResponse(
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
}