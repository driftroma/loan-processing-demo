using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications;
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
            nameof(Create),
            new { id = result.Value },
            response);
    }
}