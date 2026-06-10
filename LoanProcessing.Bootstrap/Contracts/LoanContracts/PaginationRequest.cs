using System.ComponentModel.DataAnnotations;
namespace LoanProcessing.Bootstrap.Contracts.LoanContracts;

public class PaginationRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Номер страницы должен быть больше 0")]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "Количество записей на странице должно быть от 1 до 100.")]
    public int PageSize { get; init; } = 20;
}