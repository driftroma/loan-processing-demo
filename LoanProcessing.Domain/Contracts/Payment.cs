using LoanProcessing.Common;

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
            throw new ArgumentException(PaymentErrors.LoanContractIdEmpty);

        if (paidAt == default)
            throw new ArgumentException(PaymentErrors.PaymentDateEmpty);

        if (amount <= 0)
            throw new ArgumentException(PaymentErrors.PaymentAmountIsNegative);
        Id = Guid.NewGuid();
        
        LoanContractId = loanContractId;
        PaidAt = paidAt;
        Amount = amount;
    }
}