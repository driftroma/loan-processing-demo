using LoanProcessing.Common;

namespace LoanProcessing.Application.Common;

public static class NotFoundErrors
{
    public const string LoanApplicationNotFound = "Кредитная заявка не найдена";
    public const string LoanApplicationsNotFound = "Кредитные заявки не найдены";
    public const string LoanContractNotFound = "Кредитный договор не найден";
    public static readonly AppError LoanApplicationNotFoundError = new(
        Code: "LoanApplication.NotFound",
        Message: LoanApplicationNotFound,
        Type: ErrorType.NotFound);
    public static readonly AppError LoanApplicationsNotFoundError = new(
        Code: "LoanApplications.NotFound",
        Message: LoanApplicationsNotFound,
        Type: ErrorType.NotFound);
    public static readonly AppError LoanContractNotFoundError = new(
        Code: "LoanContract.NotFound",
        Message: LoanContractNotFound,
        Type: ErrorType.NotFound);
}