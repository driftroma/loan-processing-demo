using LoanProcessing.Application.Abstractions;

namespace LoanProcessing.Infrastructure.Dates;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}