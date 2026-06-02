namespace LoanProcessing.Application.Tests;

public class TestUtils
{
    public static DateTime UtcDate(int year, int month, int day)
    {
        return new DateTime(
            year,
            month,
            day,
            0,
            0,
            0,
            DateTimeKind.Utc);
    }
}