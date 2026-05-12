namespace LoanProcessing.Domain.Contracts;

public class Payment
{
    public Guid Id { get;}
    public Guid LoanContractId { get;}
    public DateTime PaidAt { get;}
    public decimal Amount { get;}

    internal Payment(Guid loanContractId, DateTime paidAt, decimal amount)
    {
        Id = Guid.NewGuid();
        LoanContractId = loanContractId;
        PaidAt = paidAt;
        Amount = amount;
    }
}