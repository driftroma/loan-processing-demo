namespace LoanProcessing.Application.LoanContracts.Commands;

public record CloseLoanContractCommand(
    Guid LoanContractId);