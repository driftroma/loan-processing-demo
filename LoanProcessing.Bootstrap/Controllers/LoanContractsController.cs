using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.LoanContracts;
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
    private readonly ILoanApplicationService  _loanApplicationService;

    public LoanContractsController(ILoanContractService loanContractService, ILoanApplicationService loanApplicationService)
    {
        _loanContractService = loanContractService;
        _loanApplicationService = loanApplicationService;
    }
    
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateContract(
        CreateLoanContractRequest request,
        CancellationToken cancellationToken)
    {
        var queryLoanApplication = new GetLoanApplicationByIdQuery(
            request.LoanApplicationId);
        var loanApplicationResult = await _loanApplicationService.GetLoanApplicationByIdAsync(
            queryLoanApplication,
            cancellationToken);
        if (loanApplicationResult.IsFailed)
        {
            return BadRequest(loanApplicationResult.Message);
        }
        
        var commandLoanContract = new CreateLoanContractCommand(
            request.LoanApplicationId,
            request.StartDate);
        var loanContractResult = await _loanContractService.CreateFromApplicationAsync(
            commandLoanContract,
            cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return BadRequest(loanContractResult.Message);
        }

        var loanContract = loanApplicationResult.Value!;
        var response = new CreateLoanContractResponse(loanContract.Id);
        return Ok(response);
    }
    
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetLoanContractByIdQuery(id);
        var loanContractResult =  await _loanContractService.GetLoanContractByIdAsync(query,cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return BadRequest(loanContractResult.Message);
        }

        var loanContract = loanContractResult.Value!;
        
        return Ok(loanContract.ToDto());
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