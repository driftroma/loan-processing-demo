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
    public DateTime? CloseDate  { get; private set; }
    public LoanContractStatus Status { get; private set; }
    private readonly List<PaymentScheduleItem> _scheduleItems;
    private readonly List<Payment> _payments;
    public IReadOnlyCollection<PaymentScheduleItem> ScheduleItems => _scheduleItems.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();
    public decimal TotalScheduledAmount => ScheduleItems.Sum(x => x.AmountDue);
    public decimal TotalPaymentsAmount => Payments.Sum(x => x.Amount);
   
    public decimal RemainingAmount => Math.Max(0, TotalScheduledAmount - TotalPaymentsAmount);
    private bool IsFullyPaid => RemainingAmount == 0;
    public decimal DebtOn(DateTime onDate)
    {
        if (onDate == default)
            throw new ArgumentException(PaymentErrors.PaymentDateEmpty);
        var scheduledAmount  = ScheduleItems.Where(x => x.DueDate <= onDate).Sum(x => x.AmountDue);
        var paidAmount  = Payments.Where(x => x.PaidAt <= onDate).Sum(x => x.Amount);
        var debt = Math.Max(0,scheduledAmount  - paidAmount);
        return debt;
    }
    

    private LoanContract(List<PaymentScheduleItem> scheduleItems,Guid loanApplicationId, Guid borrowerId,int termMonths, decimal amount,  DateTime startDate)
    {
        _scheduleItems = scheduleItems;
        Id = Guid.NewGuid();
        _payments = new();
        LoanApplicationId = loanApplicationId;
        BorrowerId = borrowerId;
        Amount = amount;
        TermMonths = termMonths;
        StartDate = startDate;
        Status = LoanContractStatus.Active;
    }

    public static LoanContract CreateFromApprovedApplication(LoanApplication loanApplication, DateTime startDate)
    {
        
        EnsureCanCreateFrom(loanApplication, startDate);
        var scheduleItems = BuildSchedule(startDate,loanApplication.RequestedAmount,loanApplication.TermMonths);
        EnsureScheduleIsValid(
            scheduleItems,
            loanApplication.RequestedAmount,
            loanApplication.TermMonths);
        
        return new LoanContract(
            scheduleItems,
            loanApplication.Id,
            loanApplication.BorrowerId,
            loanApplication.TermMonths,
            loanApplication.RequestedAmount,
            startDate);
        
    }

    private static void EnsureScheduleIsValid(
        IReadOnlyCollection<PaymentScheduleItem> scheduleItems,
        decimal contractAmount,
        int termMonths)
    {
        if (!scheduleItems.Any())
            throw new ArgumentException(PaymentScheduleItemErrors.ScheduleIsEmpty);

        if (scheduleItems.Count != termMonths)
            throw new ArgumentException(PaymentScheduleItemErrors.CountInvalid);

        if (scheduleItems.Sum(x => x.AmountDue) != contractAmount)
            throw new ArgumentException(PaymentScheduleItemErrors.AmountInvalid);
    }

    private static void EnsureCanCreateFrom(LoanApplication loanApplication, DateTime startDate)
    {
        if (loanApplication is null)
            throw new ArgumentNullException(LoanErrors.LoanApplicationIsNull);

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
        
        if (startDate < loanApplication.ApprovedAt.Value)
        {
            throw new ArgumentException(LoanErrors.StartDateInvalid);
        }
    }

    public void CloseLoanContract(DateTime closeDate )
    {
        if (Status == LoanContractStatus.Closed)
        {
            throw new ArgumentException(LoanErrors.LoanContractIsClosed );
        }
        if (closeDate == default)
        {
            throw new ArgumentException(LoanErrors.LoanContractClosedDateIsEmpty );
        }
        if (closeDate < StartDate)
        {
            throw new ArgumentException(LoanErrors.LoanContractClosedDateEarlierStartDate );
        }
        if (!IsFullyPaid)
        {
            throw new ArgumentException(PaymentErrors.ExistNotPaidOffPayment);
        }
        Status = LoanContractStatus.Closed;
        CloseDate = closeDate;
    }

    public Payment RegisterPayment(DateTime paymentDate,decimal amount)
    {
        if (Status == LoanContractStatus.Closed)
        {
            throw new ArgumentException(LoanErrors.LoanContractIsClosed );
        }
        if (IsFullyPaid)
        {
            throw new ArgumentException(LoanErrors.LoanIsPaidOff);
        }
        if (paymentDate == default)
        {
            throw new ArgumentException(PaymentErrors.PaymentDateEmpty);
        }
        if (paymentDate < StartDate)
        {
            throw new ArgumentException(PaymentErrors.PaymentDateEarlierStartDateOfContract);
        }
        
        if (amount <= 0)
        {
            throw new ArgumentException(PaymentErrors.PaymentAmountIsNegative);
        }
        if (amount > RemainingAmount)
        {
            throw new ArgumentException(PaymentErrors.PaymentAmountIsAboveThenLoanAmount);
        }
        
        var payment = new Payment(Id, paymentDate, amount);
        _payments.Add(payment);
        return payment;
        
    }

    private static List<PaymentScheduleItem> BuildSchedule(DateTime startDate, decimal contractAmount, int termMonth)
    {
        const decimal minimalInstallment = 0.01m;
        if (contractAmount < termMonth * minimalInstallment)
        {
            throw new ArgumentException(LoanErrors.AmountTooSmallForTerm);
        }
        
        List<PaymentScheduleItem> scheduleItems  = new List<PaymentScheduleItem>();
        var monthlyPayment  = Math.Round(contractAmount / termMonth, 2, MidpointRounding.AwayFromZero);
        var totalBeforeLastMonth  = monthlyPayment  * (termMonth - 1);
       
        for (int installmentNumber  = 1; installmentNumber  <= termMonth; installmentNumber ++)
        {
            // 3. Для последнего месяца просто берем остаток от исходной суммы
            var amountDue  = (installmentNumber  == termMonth) 
                ? contractAmount - totalBeforeLastMonth  
                : monthlyPayment ;
            var dueDate = startDate.AddMonths(installmentNumber);
            
            scheduleItems.Add(
                new PaymentScheduleItem(
                    installmentNumber,
                    dueDate,
                    amountDue));
        }
        
        return scheduleItems ;
    }
    
    
}