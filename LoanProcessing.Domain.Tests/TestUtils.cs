namespace LoanProcessing.Domain.Tests;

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
            0,TimeSpan.Zero);
    }
    
    public static DateOnly UtcDateOnly(int year, int month, int day)
    {
        return   DateOnly.FromDateTime(UtcDate(year, month, day).UtcDateTime);
    }
    
    public static DateTimeOffset ToUtcDateTimeOffset(this DateOnly date)
    {
        return new DateTimeOffset(date, TimeOnly.MinValue, TimeSpan.Zero);
    }
}

