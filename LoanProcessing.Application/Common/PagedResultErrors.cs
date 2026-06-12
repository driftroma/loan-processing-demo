using LoanProcessing.Common;

namespace LoanProcessing.Application.Common;

public static class PagedResultErrors
{
    public static readonly AppError InvalidPageNumber = new(
        Code: "Pagination.InvalidPageNumber",
        Message: "Номер страницы должен быть больше нуля.",
        Type: ErrorType.Validation);

    public static readonly AppError InvalidPageSize = new(
        Code: "Pagination.InvalidPageSize",
        Message: "Размер страницы должен быть больше нуля и не больше 100.",
        Type: ErrorType.Validation);
}