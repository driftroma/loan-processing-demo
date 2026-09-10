using System.Runtime.CompilerServices;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Limits;
using LoanProcessing.Domain.Rules;
[assembly: InternalsVisibleTo("LoanProcessing.Domain.Tests")]
[assembly: InternalsVisibleTo("LoanProcessing.Infrastructure.Tests")]
[assembly: InternalsVisibleTo("LoanProcessing.Application.Tests")]
namespace LoanProcessing.Domain.Contracts;

public class LoanContract
{
    public Guid Id { get; private set;  }
    public Guid LoanApplicationId { get; private set; }
    public Guid BorrowerId { get; private set; }
    public decimal Amount { get; private set;}
    public int TermMonths { get; private set;}
    public DateOnly StartDate  { get; private set; }
    public DateTimeOffset? CloseDate  { get; private set; }
    public LoanContractStatus Status { get; private set; }
    public long Version { get; private set; }
    private readonly List<PaymentScheduleItem> _scheduleItems;
    private readonly List<Payment> _payments;
    private DateOnly? LastPaymentDate =>
        Payments.Any()
            ? Payments.Max(x => x.EffectiveDate)
            : null;
    public IReadOnlyCollection<PaymentScheduleItem> ScheduleItems => _scheduleItems.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();
    public decimal TotalScheduledAmount => ScheduleItems.Sum(x => x.AmountDue);
    public decimal TotalPaymentsAmount => Payments.Sum(x => x.Amount);
    /// <summary>
    /// Возвращает сумму, которую осталось выплатить по договору всего.
    /// </summary>
    public decimal RemainingAmount => Math.Max(0, TotalScheduledAmount - TotalPaymentsAmount);
    private bool IsFullyPaid => RemainingAmount == 0;
    /// <summary>
    /// Возвращает задолженность на конкретную дату.
    /// Учитывает только платежи и строки графика с датой меньше или равной onDate.
    /// </summary>
    public Result<decimal> DebtOn(DateOnly onDate)
    {
        if (onDate == default)
            return Result<decimal>.Failed(PaymentErrors.PaymentEffectiveDateEmpty);
        
        var scheduledAmount  = ScheduleItems.Where(x => x.DueDate <= onDate).Sum(x => x.AmountDue);
        var paidAmount  = Payments.Where(x => x.EffectiveDate <= onDate).Sum(x => x.Amount);
        var debt = Math.Max(0,scheduledAmount  - paidAmount);
        return Result<decimal>.Success(debt);
    }
    
    private LoanContract()
    {
        _scheduleItems = new List<PaymentScheduleItem>();
        _payments = new List<Payment>();
    }
    internal LoanContract(
        Guid id,
        List<PaymentScheduleItem> scheduleItems,
        Guid loanApplicationId,
        Guid borrowerId,
        int termMonths,
        decimal amount,
        DateOnly startDate)
    {
        _scheduleItems = scheduleItems;
        Id = id;
        _payments = new();
        LoanApplicationId = loanApplicationId;
        BorrowerId = borrowerId;
        Amount = amount;
        TermMonths = termMonths;
        StartDate = startDate;
        Status = LoanContractStatus.Active;
    }
    
    private void IncrementVersion()
    {
        Version++;
    }
    
    public static Result<LoanContract> CreateFromApprovedApplication(
        LoanApplication loanApplication,
        DateOnly startDate)
    {
        var canCreateResult = EnsureCanCreateFrom(loanApplication, startDate);
        if (canCreateResult.IsFailed)
            return Result<LoanContract>.Failed(canCreateResult.Error!);
        
        var scheduleCanBeBuiltResult = EnsureScheduleCanBeBuilt(
            loanApplication.RequestedAmount,
            loanApplication.TermMonths);

        if (scheduleCanBeBuiltResult.IsFailed)
            return Result<LoanContract>.Failed(scheduleCanBeBuiltResult.Error!);
        var contractId = Guid.NewGuid();
        
        var dateRangeResult = EnsureScheduleDateRange(
            startDate,
            loanApplication.TermMonths);

        if (dateRangeResult.IsFailed)
        {
            return Result<LoanContract>.Failed(dateRangeResult.Error!);
        }
        
        var scheduleItems = BuildSchedule(
            startDate,
            loanApplication.RequestedAmount,
            loanApplication.TermMonths,
            contractId);
        
        var scheduleValidationResult = EnsureScheduleIsValid(
            scheduleItems,
            loanApplication.RequestedAmount,
            loanApplication.TermMonths);
        if (scheduleValidationResult.IsFailed)
            return Result<LoanContract>.Failed(scheduleValidationResult.Error!);
        
        var contract =  new LoanContract(
            contractId,
            scheduleItems,
            loanApplication.Id,
            loanApplication.BorrowerId,
            loanApplication.TermMonths,
            loanApplication.RequestedAmount,
            startDate);
        
        return Result<LoanContract>.Success(contract);
        
    }

    private static Result EnsureScheduleIsValid(
        IReadOnlyCollection<PaymentScheduleItem> scheduleItems,
        decimal contractAmount,
        int termMonths)
    {

        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(contractAmount);
        if (checkPrecisionResult.IsFailed)
        {
            return  checkPrecisionResult;
        }
        
        if (!scheduleItems.Any())
            return Result.Failed(PaymentScheduleItemErrors.ScheduleIsEmpty);

        if (scheduleItems.Count != termMonths)
            return Result.Failed(PaymentScheduleItemErrors.CountInvalid);

        if (scheduleItems.Sum(x => x.AmountDue) != contractAmount)
            return Result.Failed(PaymentScheduleItemErrors.AmountInvalid);
        return Result.Success();
    }

    private static Result EnsureCanCreateFrom(
        LoanApplication? loanApplication,
        DateOnly startDate)
    {
        if (loanApplication is null)
            return Result.Failed(LoanErrors.LoanApplicationIsNull);
        if (startDate == default)
        {
            return Result.Failed(LoanErrors.StartDateEmpty);
        }
        
        if (!loanApplication.CanCreateContract)
        {
            return Result.Failed(LoanErrors.LoanApplicationStatusInvalid);
        }

       
        if (loanApplication.ApprovedAt is null)
        {
            return Result.Failed(LoanErrors.LoanApplicationApprovedAtMissing);
        }
        
        var approvedOn = DateOnly.FromDateTime(loanApplication.ApprovedAt.Value.UtcDateTime);
        
        if (startDate < approvedOn)
        {
            return Result.Failed(LoanErrors.StartDateInvalid);
        }

        return Result.Success();
    }

    public Result CloseLoanContract(
        DateTimeOffset closeDate )
    {
        
        if (Status == LoanContractStatus.Closed)
        {
            return Result.Failed(LoanErrors.LoanContractIsClosed );
        }
        if (closeDate == default)
        {
            return Result.Failed(LoanErrors.LoanContractClosedDateIsEmpty );
        }
        
        if (DateOnly.FromDateTime(closeDate.UtcDateTime) < StartDate)
        {
            return Result.Failed(LoanErrors.LoanContractClosedDateEarlierStartDate );
        }
        if (!IsFullyPaid)
        {
            return Result.Failed(PaymentErrors.ExistNotPaidOffPayment);
        }
        if (LastPaymentDate is not null && DateOnly.FromDateTime(closeDate.UtcDateTime) < LastPaymentDate.Value)
        {
            return Result.Failed(LoanErrors.LoanContractClosedDateEarlierLastPaymentDate);
        }
        if (closeDate.Offset != TimeSpan.Zero)
        {
            return Result.Failed(
                LoanErrors.CloseDateMustBeUtc);
        }
        Status = LoanContractStatus.Closed;
        CloseDate = closeDate;
        IncrementVersion();
        return Result.Success();
    }

    public Result<Guid>  RegisterPayment(
        DateOnly effectiveDate,
        decimal amount,
        DateTimeOffset recordedAt,
        string idempotencyKey)
    {
        if (Status == LoanContractStatus.Closed)
        {
            return  Result<Guid>.Failed(LoanErrors.LoanContractIsClosed );
        }

        if (effectiveDate == default)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentEffectiveDateEmpty);
        }
        
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(amount);
        if (checkPrecisionResult.IsFailed)
        {
            return  Result<Guid>.Failed(checkPrecisionResult.Error) ;
        }
        
        if (IsFullyPaid)
        {
            return Result<Guid>.Failed(LoanErrors.LoanIsPaidOff);
        }
        if (effectiveDate < StartDate)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentDateEarlierStartDateOfContract);
        }
        
        if (amount <= 0)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentAmountIsNegative);
        }
        if (amount > RemainingAmount)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentAmountIsGreaterThanRemainingAmount);
        }
        
        if (recordedAt == default)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentRecordedAtEmpty);
        }
        
        if (recordedAt.Offset != TimeSpan.Zero)
        {
            return Result<Guid>.Failed(
                LoanErrors.RecordedAtMustBeUtc);
        }
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result<Guid>.Failed(PaymentErrors.IdempotencyKeyEmpty);
        }
        var recordedDate = DateOnly.FromDateTime(recordedAt.UtcDateTime);
        if (effectiveDate > recordedDate)
        {
            return Result<Guid>.Failed(PaymentErrors.PaymentEffectiveDateInFuture);
        }
        if (idempotencyKey.Length >
            PaymentLimits.IdempotencyKeyMaxLength)
        {
            return Result<Guid>.Failed(
                PaymentErrors.IdempotencyKeyTooLong);
        }
        
        var payment = new Payment(Id, effectiveDate, amount, recordedAt, idempotencyKey);
        _payments.Add(payment);
        IncrementVersion();
        return Result<Guid>.Success(payment.Id);

    }

    private static List<PaymentScheduleItem> BuildSchedule(
        DateOnly startDate,
        decimal contractAmount,
        int termMonths,
        Guid contractId)
    {
        
        var scheduleItems = new List<PaymentScheduleItem>();

        var totalCentsDecimal = contractAmount * 100m;
        var totalCents = (long)totalCentsDecimal;

        var baseInstallmentCents = totalCents / termMonths;
        var remainderCents = totalCents % termMonths;

        for (var installmentNumber = 1; installmentNumber <= termMonths; installmentNumber++)
        {
            var installmentCents = baseInstallmentCents;

            if (installmentNumber == termMonths)
            {
                installmentCents += remainderCents;
            }

            var amountDue = installmentCents / 100m;
            var dueDate = startDate.AddMonths(installmentNumber);

            scheduleItems.Add(
                new PaymentScheduleItem(
                    installmentNumber,
                    dueDate,
                    amountDue,
                    contractId));
        }

        return scheduleItems;
    }
    
    private static Result EnsureScheduleCanBeBuilt(
        decimal contractAmount,
        int termMonths)
    {
        const decimal minimalInstallment = 0.01m;
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(contractAmount);
        if (checkPrecisionResult.IsFailed)
        {
            return  Result.Failed(checkPrecisionResult.Error);
        }
        if (contractAmount < termMonths * minimalInstallment)
            return Result.Failed(LoanErrors.AmountTooSmallForTerm);

        return Result.Success();
    }
    
    private static Result EnsureScheduleDateRange(
        DateOnly startDate,
        int termMonths)
    {
        if (termMonths <= 0)
        {
            return Result.Failed(LoanApplicationErrors.TermMonthInvalid);
        }

        var maxStartDate = DateOnly.MaxValue.AddMonths(-termMonths);

        if (startDate > maxStartDate)
        {
            return Result.Failed(LoanErrors.StartDateTooLate);
        }

        return Result.Success();
    }
    
}