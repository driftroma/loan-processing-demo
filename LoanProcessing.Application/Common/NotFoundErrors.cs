using LoanProcessing.Common;

namespace LoanProcessing.Application.Common;

public static class NotFoundErrors
{
    public static readonly AppError LoanApplicationNotFound = new(
        Code: "LoanApplication.NotFound",
        Message: "Кредитная заявка не найдена",
        Type: ErrorType.NotFound);
    public static readonly AppError LoanApplicationsNotFound = new(
        Code: "LoanApplications.NotFound",
        Message: "Кредитные заявки не найдены",
        Type: ErrorType.NotFound);
    public static readonly AppError LoanContractNotFound = new(
        Code: "LoanContract.NotFound",
        Message: "Кредитный договор не найден",
        Type: ErrorType.NotFound);
}