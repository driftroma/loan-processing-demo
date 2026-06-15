namespace LoanProcessing.Bootstrap.Responses;

public class LoanContractDetailResponse
{
    public Guid Id { get; private set;  }
    public Guid LoanApplicationId { get; private set;  }
    public Guid BorrowerId { get; private set;  }
    public decimal Amount { get; private set;  }
    public int TermMonths { get; private set;}
    public DateTime StartDate  { get; private set;  }
    public DateTime? CloseDate  { get; private set;  }
    public LoanContractStatusDetail Status { get; private set;  }
    public IReadOnlyCollection<PaymentScheduleItemDetail> PaymentScheduleItems { get; private set;  }
    public IReadOnlyCollection<PaymentDetail>  PaymentDetails { get; private set;  }

    public LoanContractDetailResponse(
        Guid id,
        Guid loanApplicationId,
        Guid borrowerId,
        decimal amount,
        int termMonths,
        DateTime startDate,
        DateTime? closeDate,
        LoanContractStatusDetail status,
        IReadOnlyCollection<PaymentScheduleItemDetail> paymentScheduleItems,
        IReadOnlyCollection<PaymentDetail> paymentDetails)
    {
        Id = id;
        LoanApplicationId = loanApplicationId;
        BorrowerId = borrowerId;
        Amount = amount;
        TermMonths = termMonths;
        StartDate = startDate;
        CloseDate = closeDate;
        Status = status;
        PaymentScheduleItems = paymentScheduleItems;
        PaymentDetails = paymentDetails;
    }
}


public record PaymentDetail(
    Guid Id,
    Guid LoanContractId,
    DateTime PaidAt,
    decimal Amount
);

public record PaymentScheduleItemDetail(
    Guid Id,
    Guid LoanContractId,
    int InstallmentNumber,
    DateTime DueDate,
    decimal AmountDue
);

public enum LoanContractStatusDetail
{
    Active,
    Closed
}