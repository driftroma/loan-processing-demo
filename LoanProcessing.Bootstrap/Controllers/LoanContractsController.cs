using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Bootstrap.Extension;
using LoanProcessing.Bootstrap.Utlis;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Bootstrap.Controllers;

[ApiController]
[Route("api/loan-contracts")]
public class LoanContractsController : ControllerBase
{
    private readonly ILoanContractHandler _loanContractHandler;
    private readonly ILoanApplicationHandler  _loanApplicationHandler;

    public LoanContractsController(ILoanContractHandler loanContractHandler, ILoanApplicationHandler loanApplicationHandler)
    {
        _loanContractHandler = loanContractHandler;
        _loanApplicationHandler = loanApplicationHandler;
    }
    
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateContract(
        CreateLoanContractRequest request,
        CancellationToken cancellationToken)
    {
        var queryLoanApplication = new GetLoanApplicationByIdQuery(
            request.LoanApplicationId);
        var loanApplicationResult = await _loanApplicationHandler.GetLoanApplicationByIdAsync(
            queryLoanApplication,
            cancellationToken);
        if (loanApplicationResult.IsFailed)
        {
            return this.ToActionResult(loanApplicationResult.Error!);
        }
        
        var commandLoanContract = new CreateLoanContractCommand(
            request.LoanApplicationId,
            request.StartDate);
        var loanContractResult = await _loanContractHandler.CreateFromApplicationAsync(
            commandLoanContract,
            cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToActionResult(loanContractResult.Error!);
        }

        var loanContractId = loanContractResult.Value!;
        var response = new CreateLoanContractResponse(loanContractId);
        return CreatedAtAction(
            nameof(GetById),
            new { id = loanContractId },
            response);
    }
    
    [HttpPost("{id}/payments")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterPayment(
        [FromRoute] Guid id,
        CreateLoanContractRequest request,
        CancellationToken cancellationToken)
    {
        var queryLoanApplication = new GetLoanApplicationByIdQuery(
            request.LoanApplicationId);
        var loanApplicationResult = await _loanApplicationHandler.GetLoanApplicationByIdAsync(
            queryLoanApplication,
            cancellationToken);
        if (loanApplicationResult.IsFailed)
        {
            return this.ToActionResult(loanApplicationResult.Error!);
        }
        
        var commandLoanContract = new CreateLoanContractCommand(
            request.LoanApplicationId,
            request.StartDate);
        var loanContractResult = await _loanContractHandler.CreateFromApplicationAsync(
            commandLoanContract,
            cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToActionResult(loanContractResult.Error!);
        }

        var loanContractId = loanContractResult.Value!;
        var response = new CreateLoanContractResponse(loanContractId);
        return CreatedAtAction(
            nameof(GetById),
            new { id = loanContractId },
            response);
    }
    
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetLoanContractByIdQuery(id);
        var loanContractResult =  await _loanContractHandler.GetLoanContractByIdAsync(query,cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToActionResult(loanContractResult.Error!);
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
        var contractsResult = await _loanContractHandler.GetLoanContractsAsync(query,cancellationToken);
        if (contractsResult.IsFailed)
        {
            return this.ToActionResult(contractsResult.Error!);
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