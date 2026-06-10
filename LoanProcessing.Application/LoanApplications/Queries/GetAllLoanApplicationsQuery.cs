namespace LoanProcessing.Application.LoanApplications.Queries;

public record GetAllLoanApplicationsQuery(
    int  PageNumber,
    int PageSize);