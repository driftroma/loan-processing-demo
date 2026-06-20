using LoanProcessing.Common;

namespace LoanProcessing.Domain.Rules;

internal static class MoneyPrecisionRule
{
    
    internal static Result EnsureMoneyPrecision(decimal value)
    {
        if (decimal.Round(value, 2) != value)
            return Result.Failed(MoneyErrors.PrecisionError);

        return Result.Success();
    }
}