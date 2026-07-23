using LoanProcessing.Application.Abstractions;

namespace LoanProcessing.Application.Tests.Fake;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;

    public DateTimeOffset UtcNow { get; set; }
}