using LoanProcessing.Api.Contracts.Common;
using LoanProcessing.Api.Contracts.LoanContracts;
using LoanProcessing.Api.Extensions;
using LoanProcessing.Api.Mappers;
using LoanProcessing.Api.Responses;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Commands;
using LoanProcessing.Application.LoanContracts.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LoanProcessing.Api.Controllers;

[ApiController]
[Route("api/loan-contracts")]
public class LoanContractsController : ControllerBase
{
    private readonly ILoanContractHandler _loanContractHandler;

    public LoanContractsController(ILoanContractHandler loanContractHandler)
    {
        _loanContractHandler = loanContractHandler;
    }
    
    [HttpPost]
    [ProducesResponseType(typeof(CreateLoanContractResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateContract(
        CreateLoanContractRequest request,
        CancellationToken cancellationToken)
    {
        var commandLoanContract = new CreateLoanContractCommand(
            request.LoanApplicationId,
            request.StartDate
            );
        var loanContractResult = await _loanContractHandler.CreateFromApplicationAsync(
            commandLoanContract,
            cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToProblemDetailsResult(loanContractResult.Error);
        }

        var loanContractId = loanContractResult.Value;
        var response = new CreateLoanContractResponse(loanContractId);
        return CreatedAtAction(
            nameof(GetById),
            new { id = loanContractId },
            response);
    }
    
    [HttpPost("{id:guid}/payments")]
    [ProducesResponseType(
        typeof(RegisterPaymentResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterPayment(
        [FromRoute] Guid id,
        RegisterPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RegisterPaymentCommand(
            LoanContractId: id,
            EffectiveDate: request.EffectiveDate,
            Amount: request.Amount,
            IdempotencyKey: request.IdempotencyKey);

        var result = await _loanContractHandler.RegisterPaymentAsync(command, cancellationToken);

        if (result.IsFailed)
        {
            return this.ToProblemDetailsResult(result.Error);
        }

        var response = new RegisterPaymentResponse(result.Value);
        return Ok(response);
    }
    
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LoanContractDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetLoanContractByIdQuery(id);
        var loanContractResult =  await _loanContractHandler.GetLoanContractByIdAsync(query,cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToProblemDetailsResult(loanContractResult.Error);
        }

        var loanContract = loanContractResult.Value;
        
        return Ok(loanContract.ToResponse());
    }


    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<LoanContractListItemResponse>), StatusCodes.Status200OK)]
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
            return this.ToProblemDetailsResult(contractsResult.Error);
        }
        
        var response = contractsResult.Value
            .ToPagedResponse(x => x.ToResponse());
        return Ok(response);
    }
    
    [HttpGet("{id:guid}/debt")]
    [ProducesResponseType(typeof(decimal), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDebt(Guid id, [FromQuery] GetDebtRequest request, CancellationToken cancellationToken)
    {
        var query = new GetDebtQuery(id,request.OnDate);
        var loanContractResult =  await _loanContractHandler.GetDebtAsync(query,cancellationToken);
        if (loanContractResult.IsFailed)
        {
            return this.ToProblemDetailsResult(loanContractResult.Error);
        }

        var debt = loanContractResult.Value;
        
        return Ok(debt);
    }
    
    [HttpPost("{id:guid}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CloseContract(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var commandCloseContract = new CloseLoanContractCommand(
            LoanContractId:id);
        var closeContractResult = await _loanContractHandler.CloseContractAsync(commandCloseContract,cancellationToken);
        return closeContractResult.IsFailed ? this.ToProblemDetailsResult(closeContractResult.Error) : NoContent();
    }
}