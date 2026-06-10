using LoanProcessing.Application.Common;
using LoanProcessing.Bootstrap.Common;

namespace LoanProcessing.Bootstrap.Utlis;

public static class PagedResponseMapper
{
    public static PagedResponse<TResponse> ToPagedResponse<TSource, TResponse>(
        this PagedResult<TSource> result,
        Func<TSource, TResponse> map)
    {
        var items = result.Items
            .Select(map)
            .ToList();

        return new PagedResponse<TResponse>(
            items,
            result.PageNumber,
            result.PageSize,
            result.TotalCount);
    }
}