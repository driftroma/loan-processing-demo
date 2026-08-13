namespace LoanProcessing.Domain.Limits;

public static class LoanApplicationLimits
{
    public const int MinTermMonths = 1;
    public const int MaxTermMonths = 360;

    public const decimal MinAmount = 0.01m;
    public const decimal MaxAmount = 10_000_000m;

    public const int IdempotencyKeyMaxLength = 100;
    public const int RejectionReasonMaxLength = 500;
}