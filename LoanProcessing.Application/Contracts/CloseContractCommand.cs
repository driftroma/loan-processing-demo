namespace LoanProcessing.Application.Contracts;

public record CloseContractCommand(Guid LoanContractId, DateTime CloseDate);