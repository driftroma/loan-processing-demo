using LoanProcessing.Common;
using LoanProcessing.Domain.Rules;

namespace LoanProcessing.Domain.Contracts;

public class Payment
{
    public Guid Id { get; private set; }
    public Guid LoanContractId { get; private set; }
    public DateOnly EffectiveDate { get; private set;}
    public DateTimeOffset RecordedAt { get; private set; }
    public decimal Amount { get; private set;}
    public string IdempotencyKey { get; private set; } = null!;
    
    private Payment()
    {
    }
    internal Payment(
        Guid loanContractId,
        DateOnly effectiveDate,
        decimal amount,
        DateTimeOffset recordedAt,
        string idempotencyKey)
    {
        if (loanContractId == Guid.Empty)
            throw new ArgumentException(PaymentErrors.LoanContractIdEmpty.Message);

        if (effectiveDate == default)
            throw new ArgumentException(PaymentErrors.PaymentEffectiveDateEmpty.Message);
        
        if (recordedAt == default)
            throw new ArgumentException(PaymentErrors.PaymentRecordedAtEmpty.Message);
        
        if (amount <= 0)
            throw new ArgumentException(PaymentErrors.PaymentAmountIsNegative.Message);
        
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(amount);
        if (checkPrecisionResult.IsFailed)
        {
            throw new ArgumentException(checkPrecisionResult.Error.Message);
        }
        
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException(PaymentErrors.IdempotencyKeyEmpty.Message);
        
        Id = Guid.NewGuid();
        LoanContractId = loanContractId;
        EffectiveDate = effectiveDate;
        Amount = amount;
        RecordedAt = recordedAt;
        IdempotencyKey = idempotencyKey;
    }
}