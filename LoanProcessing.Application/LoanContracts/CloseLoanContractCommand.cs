namespace LoanProcessing.Application.LoanContracts;

public record CloseLoanContractCommand(
    Guid LoanContractId,
    DateTime CloseDate);