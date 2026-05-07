using System.Runtime.InteropServices.ObjectiveC;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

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
    public decimal TotalScheduledAmount => _scheduleItems.Sum(x => x.Amount);
    private readonly List<ScheduleItem> _scheduleItems;
    public IReadOnlyCollection<ScheduleItem> ScheduleItems => _scheduleItems.AsReadOnly();

    private LoanContract(List<ScheduleItem> scheduleItems,Guid loanApplicationId, Guid borrowerId,int termMonth, decimal amount,  DateTime createdAt)
    {
        _scheduleItems = scheduleItems;
        Id = Guid.NewGuid();
        LoanApplicationId = loanApplicationId;
        BorrowerId = borrowerId;
        Amount = amount;
        TermMonth = termMonth;
        CreatedAt = createdAt;
        Status = LoanStatus.Active;
    }

    public static LoanContract CreateFromApprovedApplication(LoanApplication loanApplication)
    {
        if (!loanApplication.CanCreateContract)
        {
            throw new ArgumentException(LoanErrors.LoanApplicationStatusInvalid);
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
            throw new ArgumentException(LoanErrors.LoanAmountInvalid);
        }

        var termMonth = loanApplication.TermMonths;
        if (termMonth <= 0)
        {
            throw  new ArgumentException(LoanErrors.TermMonthInvalid);
        }
        var scheduleItems = BuildSchedule(createdAt,loanAmount,termMonth);
        
        
        return new LoanContract(scheduleItems,loanApplictionId, borrowerId, termMonth, loanAmount, createdAt);
        
    }

    private static List<ScheduleItem> BuildSchedule(DateTime createdAt, decimal loanAmount, int termMonth)
    {
        List<ScheduleItem> scheduleItems = new List<ScheduleItem>();
        var monthPayment = Math.Round(loanAmount / termMonth, 2, MidpointRounding.AwayFromZero);
        var totalPaidBeforeLastMonth = monthPayment * (termMonth - 1);
        for (int rowNumber = 1; rowNumber <= termMonth; rowNumber++)
        {
            // 3. Для последнего месяца просто берем остаток от исходной суммы
            var currentPayment = (rowNumber == termMonth) 
                ? loanAmount - totalPaidBeforeLastMonth 
                : monthPayment;
            var scheduleItem = new ScheduleItem(rowNumber, createdAt.AddMonths(rowNumber), currentPayment);
            scheduleItems.Add(scheduleItem);
        }
        
        if (scheduleItems.Sum(x => x.Amount) != loanAmount)
        {
            throw new ArgumentException(LoanErrors.ScheduleItemAmountInvalid);
        }
        var rowNumbers = scheduleItems.Select(x => x.RowNumber).ToArray();
        var checkResult = CheckDoublesInSchedule(rowNumbers) ;
        if (checkResult.Any())
        {
            throw new ArgumentException(LoanErrors.ExistDuplicatedRowNumber + string.Join(",", rowNumbers));
        }
        if (scheduleItems.Count != termMonth)
        {
            throw new ArgumentException(LoanErrors.ScheduleItemCountInvalid);
        }
        
        return scheduleItems;
    }

    private static int[] CheckDoublesInSchedule(int[] numbers)
    {
        var duplicates = numbers.GroupBy(x => x)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToArray();

        return duplicates;
    }
    
    public class ScheduleItem
    {
        public int RowNumber { get; }
        public DateTime ScheduleDate  { get; }
        public decimal Amount  { get; }

        public ScheduleItem(int rowNumber, DateTime scheduleDate, decimal amount)
        {
            if (rowNumber <= 0)
            {
                throw new ArgumentException(LoanErrors.ScheduleItemLineNumberInvalid);
            }

            if (scheduleDate == default)
            {
                throw new ArgumentException(LoanErrors.ScheduleItemPaymentDateEmpty);
            }
            if (amount <= 0)
            {
                throw new ArgumentException(LoanErrors.ScheduleAmountInvalid);
            }
            RowNumber = rowNumber;
            ScheduleDate = scheduleDate;
            Amount = amount;
        }
    }
   
}