using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Domain.Contracts;

public class LoanContract
{
    public Guid Id { get;  }
    public Guid LoanApplicationId { get; }
    public Guid BorrowerId { get; }
    public decimal Amount { get;}
    public int TermMonths { get;}
    public DateTime StartDate  { get; }
    public LoanContractStatus Status { get; private set; }
    public decimal TotalScheduledAmount => _scheduleItems.Sum(x => x.AmountDue);
    private readonly List<PaymentScheduleItem> _scheduleItems;
    public IReadOnlyCollection<PaymentScheduleItem> ScheduleItems => _scheduleItems.AsReadOnly();

    private LoanContract(List<PaymentScheduleItem> scheduleItems,Guid loanApplicationId, Guid borrowerId,int termMonths, decimal amount,  DateTime startDate)
    {
        _scheduleItems = scheduleItems;
        Id = Guid.NewGuid();
        LoanApplicationId = loanApplicationId;
        BorrowerId = borrowerId;
        Amount = amount;
        TermMonths = termMonths;
        StartDate = startDate;
        Status = LoanContractStatus.Active;
    }

    public static LoanContract CreateFromApprovedApplication(LoanApplication loanApplication, DateTime startDate)
    {
        if (!loanApplication.CanCreateContract)
        {
            throw new ArgumentException(LoanErrors.LoanApplicationStatusInvalid);
        }

        if (startDate == default)
        {
            throw new ArgumentException(LoanErrors.StartDateEmpty);
        }
        if (loanApplication.ApprovedAt is null)
        {
            throw new ArgumentException(LoanErrors.LoanApplicationApprovedAtMissing);
        }
        
        if (startDate < loanApplication.ApprovedAt)
        {
            throw new ArgumentException(LoanErrors.StartDateInvalid);
        }
        var createdAt = loanApplication.CreatedAt;
        if (createdAt == default)
        {
            throw new ArgumentException(LoanErrors.CreatedDateEmpty);
        }
        
        var loanApplictionId = loanApplication.Id;
        if (loanApplictionId == Guid.Empty)
        {
            throw new ArgumentException(LoanErrors.LoanApplicationIdEmpty);
        }
        
        var borrowerId = loanApplication.BorrowerId;
        if (borrowerId == Guid.Empty)
        {
            throw new ArgumentException(LoanErrors.BorrowerIdEmpty);
        }
        
        var loanAmount = loanApplication.RequestedAmount;
        if (loanAmount <= 0)
        {
            throw new ArgumentException(LoanErrors.AmountInvalid);
        }

        var termMonth = loanApplication.TermMonths;
        if (termMonth <= 0)
        {
            throw  new ArgumentException(LoanErrors.TermMonthsInvalid);
        }
        
        var scheduleItems = BuildSchedule(startDate,loanApplication.RequestedAmount,loanApplication.TermMonths);
        if (!scheduleItems.Any())
        {
            throw new ArgumentException(PaymentScheduleItemErrors.ScheduleIsEmpty);
        }

        if (scheduleItems.Sum(x => x.AmountDue) != loanAmount)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.AmountInvalid);
        }

        if (scheduleItems.Count != termMonth)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.CountInvalid);
        }
        return new LoanContract(
            scheduleItems,
            loanApplictionId,
            borrowerId,
            termMonth,
            loanAmount,
            startDate);
        
    }

    private static List<PaymentScheduleItem> BuildSchedule(DateTime BuildSchedule, decimal contractAmount, int termMonth)
    {
        const decimal minimalInstallment = 0.01m;
        if (contractAmount < termMonth * minimalInstallment)
        {
            throw new ArgumentException(LoanErrors.AmountTooSmallForTerm);
        }
        
        List<PaymentScheduleItem> paymentScheduleItems = new List<PaymentScheduleItem>();
        var monthPayment = Math.Round(contractAmount / termMonth, 2, MidpointRounding.AwayFromZero);
        var totalPaidBeforeLastMonth = monthPayment * (termMonth - 1);
       
        for (int rowNumber = 1; rowNumber <= termMonth; rowNumber++)
        {
            // 3. Для последнего месяца просто берем остаток от исходной суммы
            var currentPayment = (rowNumber == termMonth) 
                ? contractAmount - totalPaidBeforeLastMonth 
                : monthPayment;
            var paymentScheduleItem = new PaymentScheduleItem(rowNumber, BuildSchedule.AddMonths(rowNumber), currentPayment);
            paymentScheduleItems.Add(paymentScheduleItem);
        }
        
        if (paymentScheduleItems.Sum(x => x.AmountDue) != contractAmount)
        {
            throw new ArgumentException(LoanErrors.AmountInvalid);
        }
        return paymentScheduleItems;
    }
}