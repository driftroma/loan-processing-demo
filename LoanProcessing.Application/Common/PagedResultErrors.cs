namespace LoanProcessing.Application.Common;

public static class PagedResultErrors
{
    public const string InvalidPageNumber = "Номер страницы должен быть больше 0";
    public const string InvalidPageSize = "Размер страницы должен быть больше 0 и меньше 100";
}