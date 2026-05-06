using LoanProcessing.Domain.Contracts.Schedule;

namespace LoanProcessing.Domain.Contracts;

public class LoanContract
{
    public Guid Id { get;  }
    public Guid LoanApplicationId { get; }
    public Guid BorrowerId { get; }
    public decimal Amount { get;}
    public int TermMonth { get;}
    public DateTime CreatedAt  { get; }
    public LoanStatus Status { get; private set; }
    private List<SceduleItem> _scheduleItems;
}