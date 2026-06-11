using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Bootstrap.Utlis;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Bootstrap.Controllers;

[ApiController]
[Route("api/loan-contracts")]
public class LoanContractsController : ControllerBase
{
    private readonly ILoanContractService _loanContractService;

    public LoanContractsController(ILoanContractService loanContractService)
    {
        _loanContractService = loanContractService;
    }
    
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationRequest request,
        CancellationToken cancellationToken)
    {
        var query = new GetAllLoanContractsQuery(
            request.PageNumber,
            request.PageSize);
        var contractsResult = await _loanContractService.GetLoanContractsAsync(query,cancellationToken);
        if (contractsResult.IsFailed)
        {
            return BadRequest(new
            {
                error = contractsResult.Message
            });
        }

        var contracts = contractsResult.Value!;
        var response = contracts.ToPagedResponse(contract =>
            new LoanContractListItemResponse
            (
                contract.Id,
                contract.LoanApplicationId,
                contract.BorrowerId,
                contract.Amount,
                contract.TermMonths,
                contract.StartDate,
                contract.CloseDate,
                (LoanContractStatusDto)contract.Status

            ));
        return Ok(response);
    }
}