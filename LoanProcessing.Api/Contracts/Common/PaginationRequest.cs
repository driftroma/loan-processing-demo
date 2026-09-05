using System.ComponentModel.DataAnnotations;
using LoanProcessing.Application.Common;

namespace LoanProcessing.Api.Contracts.Common;

public class PaginationRequest
{
    [Range(1, PaginationLimits.MaxPageNumber,
        ErrorMessage = "Номер страницы должен быть от 1 до 10000.")]
    public int PageNumber { get; init; } = 1;

    [Range(1, PaginationLimits.MaxPageSize,
        ErrorMessage = "Количество записей на странице должно быть от 1 до 100.")]
    public int PageSize { get; init; } = 20;
}