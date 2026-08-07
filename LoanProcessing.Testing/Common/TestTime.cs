namespace LoanProcessing.Testing.Common;

public static class TestTime
{
    public static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset SubmittedAt =
        new(2026, 1, 2, 11, 0, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset ApprovedAt =
        new(2026, 1, 3, 12, 0, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset RejectedAt =
        new(2026, 1, 3, 12, 0, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset PaymentRecordedAt =
        new(2026, 2, 4, 15, 30, 0, TimeSpan.Zero);

    public static readonly DateTimeOffset ClosedAt =
        new(2026, 2, 5, 16, 0, 0, TimeSpan.Zero);
    
    public static readonly DateTimeOffset LoanContractCreated =
        new(2026, 1, 4, 15, 30, 0, TimeSpan.Zero);
}