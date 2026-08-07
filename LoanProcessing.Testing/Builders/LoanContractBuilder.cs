using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Testing.Builders;

public sealed class LoanContractBuilder
{
    private readonly TargetState _targetState;

    private LoanApplication? _application;

    private DateOnly _startDate = TestDates.ContractStartDate;

    private Guid _borrowerId = Guid.NewGuid();
    private int _termMonths = 12;
    private decimal _requestedAmount = 100_000m;
    private string _idempotencyKey = $"test-{Guid.NewGuid():N}";

    private DateTimeOffset _applicationCreatedAt = TestTime.CreatedAt;
    private DateTimeOffset _applicationSubmittedAt = TestTime.SubmittedAt;
    private DateTimeOffset _applicationApprovedAt = TestTime.ApprovedAt;

    private DateOnly _fullPaymentEffectiveDate =
        TestDates.PaymentEffectiveDate;

    private DateTimeOffset _fullPaymentRecordedAt =
        TestTime.PaymentRecordedAt;

    private DateTimeOffset _closedAt =
        TestTime.ClosedAt;

    private readonly List<PaymentSeed> _payments = [];

    private LoanContractBuilder(TargetState targetState)
    {
        _targetState = targetState;
    }

    public static LoanContractBuilder Active()
    {
        return new LoanContractBuilder(TargetState.Active);
    }

    public static LoanContractBuilder FullyPaid()
    {
        return new LoanContractBuilder(TargetState.FullyPaid);
    }

    public static LoanContractBuilder Closed()
    {
        return new LoanContractBuilder(TargetState.Closed);
    }

    public LoanContractBuilder WithApplication(
        LoanApplication application)
    {
        _application = application;
        return this;
    }

    public LoanContractBuilder WithStartDate(DateOnly startDate)
    {
        _startDate = startDate;
        return this;
    }

    public LoanContractBuilder WithBorrowerId(Guid borrowerId)
    {
        _borrowerId = borrowerId;
        return this;
    }

    public LoanContractBuilder WithTermMonths(int termMonths)
    {
        _termMonths = termMonths;
        return this;
    }

    public LoanContractBuilder WithRequestedAmount(
        decimal requestedAmount)
    {
        _requestedAmount = requestedAmount;
        return this;
    }

    public LoanContractBuilder WithIdempotencyKey(
        string idempotencyKey)
    {
        _idempotencyKey = idempotencyKey;
        return this;
    }

    public LoanContractBuilder WithApplicationCreatedAt(
        DateTimeOffset createdAt)
    {
        _applicationCreatedAt = createdAt;
        return this;
    }

    public LoanContractBuilder WithApplicationSubmittedAt(
        DateTimeOffset submittedAt)
    {
        _applicationSubmittedAt = submittedAt;
        return this;
    }

    public LoanContractBuilder WithApplicationApprovedAt(
        DateTimeOffset approvedAt)
    {
        _applicationApprovedAt = approvedAt;
        return this;
    }

    public LoanContractBuilder WithPayment(
        DateOnly effectiveDate,
        decimal amount,
        DateTimeOffset recordedAt)
    {
        _payments.Add(
            new PaymentSeed(
                effectiveDate,
                amount,
                recordedAt));

        return this;
    }

    public LoanContractBuilder WithFullPaymentAt(
        DateOnly effectiveDate,
        DateTimeOffset recordedAt)
    {
        _fullPaymentEffectiveDate = effectiveDate;
        _fullPaymentRecordedAt = recordedAt;

        return this;
    }

    public LoanContractBuilder WithClosedAt(
        DateTimeOffset closedAt)
    {
        _closedAt = closedAt;
        return this;
    }

    public LoanContract Build()
    {
        var application = _application
            ?? BuildApprovedApplication();

        var contractResult =
            LoanContract.CreateFromApprovedApplication(
                application,
                _startDate);

        var contract = GetValueOrThrow(
            contractResult,
            "create loan contract");

        foreach (var payment in _payments)
        {
            EnsureSuccess(
                contract.RegisterPayment(
                    payment.EffectiveDate,
                    payment.Amount,
                    payment.RecordedAt),
                "register seeded payment");
        }

        switch (_targetState)
        {
            case TargetState.Active:
                return contract;

            case TargetState.FullyPaid:
                PayRemainingAmount(contract);
                return contract;

            case TargetState.Closed:
                PayRemainingAmount(contract);

                EnsureSuccess(
                    contract.CloseLoanContract(_closedAt),
                    "close loan contract");

                return contract;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(_targetState),
                    _targetState,
                    "Unsupported loan contract state.");
        }
    }

    private LoanApplication BuildApprovedApplication()
    {
        return LoanApplicationBuilder
            .Approved()
            .WithBorrowerId(_borrowerId)
            .WithTermMonths(_termMonths)
            .WithRequestedAmount(_requestedAmount)
            .WithIdempotencyKey(_idempotencyKey)
            .WithCreatedAt(_applicationCreatedAt)
            .WithSubmittedAt(_applicationSubmittedAt)
            .WithApprovedAt(_applicationApprovedAt)
            .Build();
    }

    private void PayRemainingAmount(LoanContract contract)
    {
        if (contract.RemainingAmount == 0)
        {
            return;
        }

        EnsureSuccess(
            contract.RegisterPayment(
                effectiveDate: _fullPaymentEffectiveDate,
                amount: contract.RemainingAmount,
                recordedAt: _fullPaymentRecordedAt),
            "fully pay loan contract");
    }

    private static T GetValueOrThrow<T>(
        Result<T> result,
        string operation)
    {
        if (result.IsFailed)
        {
            throw new InvalidOperationException(
                $"Test setup failed to {operation}. " +
                $"{result.Error?.Code}: {result.Error?.Message}");
        }

        return result.Value
            ?? throw new InvalidOperationException(
                $"Test setup failed to {operation}: value is null.");
    }

    private static void EnsureSuccess(
        Result result,
        string operation)
    {
        if (result.IsFailed)
        {
            throw new InvalidOperationException(
                $"Test setup failed to {operation}. " +
                $"{result.Error?.Code}: {result.Error?.Message}");
        }
    }

    private sealed record PaymentSeed(
        DateOnly EffectiveDate,
        decimal Amount,
        DateTimeOffset RecordedAt);

    private enum TargetState
    {
        Active,
        FullyPaid,
        Closed
    }
}