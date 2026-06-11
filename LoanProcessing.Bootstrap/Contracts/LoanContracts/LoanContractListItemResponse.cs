namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public record LoanContractListItemResponse(
    Guid Id,
    Guid LoanApplicationId ,
    Guid BorrowerId,
    decimal Amount,
    int TermMonths ,
    DateTime StartDate ,
    DateTime? CloseDate ,
    LoanContractStatusDto Status
);

public enum LoanContractStatusDto
{
    Active,
    Closed
}