using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Rules;

namespace LoanProcessing.Domain.Contracts;

public class Payment
{
    public Guid Id { get; private set; }
    public Guid LoanContractId { get; private set; }
    public DateTime PaidAt { get; private set;}
    public decimal Amount { get; private set;}
    
    private Payment()
    {
    }
    internal Payment(Guid loanContractId, DateTime paidAt, decimal amount)
    {
        if (loanContractId == Guid.Empty)
            throw new ArgumentException(PaymentErrors.LoanContractIdEmpty.Message);

        if (paidAt == default)
            throw new ArgumentException(PaymentErrors.PaymentDateEmpty.Message);
        
        if (paidAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException(LoanErrors.UtcFormatDateInvalid.Message);

        if (amount <= 0)
            throw new ArgumentException(PaymentErrors.PaymentAmountIsNegative.Message);
        
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(amount);
        if (checkPrecisionResult.IsFailed)
        {
            throw new ArgumentException(checkPrecisionResult.Error.Message);
        }
        
        Id = Guid.NewGuid();
        
        LoanContractId = loanContractId;
        PaidAt = paidAt;
        Amount = amount;
    }
}