namespace LoanProcessing.Application.LoanContracts.Queries;

public record GetAllLoanContractsQuery (
    int  PageNumber,
    int PageSize
);