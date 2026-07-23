namespace LoanProcessing.Application.Tests;

public static class TestUtils
{
    public static DateOnly GetDateOnly(int year, int month, int day)
    {
        return new DateOnly(
            year,
            month,
            day);
    }
    
    public static DateOnly ToUtcDateOnly(this DateTimeOffset date)
    {
        return DateOnly.FromDateTime(date.UtcDateTime);
    }
    
    public static DateTimeOffset ToUtcDateTimeOffset(this DateOnly date)
    {
        return new DateTimeOffset(date, TimeOnly.MinValue, TimeSpan.Zero);
    }
}