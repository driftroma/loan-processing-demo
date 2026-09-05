namespace LoanProcessing.Common;

public static class PaginationHelper
{
    /// <summary>
    /// Вычисляет offset для пагинации с защитой от переполнения int.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Бросается, если вычисленный offset превышает int.MaxValue.
    /// </exception>
    public static int CalculateSkip(int pageNumber, int pageSize)
    {
        var skip = (long)(pageNumber - 1) * pageSize;

        if (skip > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Computed offset exceeds the maximum supported value.");
        }

        return (int)skip;
    }
}