namespace LoanProcessing.Infrastructure.Tests;

public static class TestUtils
{
    public static DateTimeOffset UtcDate(int year, int month, int day)
    {
        return new DateTimeOffset(
            year,
            month,
            day,
            0,
            0,
            0,
            TimeSpan.Zero);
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