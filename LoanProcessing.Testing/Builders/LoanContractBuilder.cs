using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Testing.Builders;

public sealed class LoanContractBuilder
{
    private readonly TargetState _targetState;
    private readonly LoanApplication _application;

    private DateOnly _startDate = TestDates.ContractStartDate;

    private DateOnly _fullPaymentEffectiveDate =
        TestDates.PaymentEffectiveDate;

    private DateTimeOffset _fullPaymentRecordedAt =
        TestTime.PaymentRecordedAt;

    private DateTimeOffset _closedAt =
        TestTime.ClosedAt;

    private readonly List<PaymentSeed> _payments = [];

    private LoanContractBuilder(
        TargetState targetState,
        LoanApplication application)
    {
        _targetState = targetState;
        _application = application
            ?? throw new ArgumentNullException(nameof(application));
    }

    public static LoanContractBuilder Active(
        LoanApplication application)
    {
        return new LoanContractBuilder(
            TargetState.Active,
            application);
    }

    public static LoanContractBuilder FullyPaid(
        LoanApplication application)
    {
        return new LoanContractBuilder(
            TargetState.FullyPaid,
            application);
    }

    public static LoanContractBuilder Closed(
        LoanApplication application)
    {
        return new LoanContractBuilder(
            TargetState.Closed,
            application);
    }

    public LoanContractBuilder WithStartDate(
        DateOnly startDate)
    {
        _startDate = startDate;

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
        var contractResult =
            LoanContract.CreateFromApprovedApplication(
                _application,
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

    private void PayRemainingAmount(
        LoanContract contract)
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