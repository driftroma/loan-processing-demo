using LoanProcessing.Common;

namespace LoanProcessing.Domain.Contracts;

public class Payment
{
    public Guid Id { get;}
    public Guid LoanContractId { get;}
    public DateTime PaidAt { get;}
    public decimal Amount { get;}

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