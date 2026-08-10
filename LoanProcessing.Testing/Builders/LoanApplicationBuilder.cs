using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Testing.Common;

namespace LoanProcessing.Testing.Builders;

public sealed class LoanApplicationBuilder
{
    private readonly TargetState _targetState;
    
    private Guid _borrowerId = Guid.NewGuid();
    private int _termMonths = 12;
    private decimal _requestedAmount = 100_000m;
    private DateTimeOffset _createdAt = TestTime.CreatedAt;
    private string _idempotencyKey = $"test-{Guid.NewGuid():N}";

    private DateTimeOffset? _submittedAt;
    private DateTimeOffset? _approvedAt;
    private DateTimeOffset? _rejectedAt;
    private string _rejectionReason = "Test rejection reason";

    private LoanApplicationBuilder(TargetState targetState)
    {
        _targetState = targetState;
    }

    public static LoanApplicationBuilder Draft()
    {
        return new LoanApplicationBuilder(TargetState.Draft);
    }

    public static LoanApplicationBuilder Submitted()
    {
        return new LoanApplicationBuilder(TargetState.Submitted);
    }

    public static LoanApplicationBuilder Approved()
    {
        return new LoanApplicationBuilder(TargetState.Approved);
    }

    public static LoanApplicationBuilder Rejected()
    {
        return new LoanApplicationBuilder(TargetState.Rejected);
    }

    public static LoanApplicationBuilder ContractCreated()
    {
        return new LoanApplicationBuilder(TargetState.ContractCreated);
    }

    public LoanApplicationBuilder WithBorrowerId(Guid borrowerId)
    {
        _borrowerId = borrowerId;
        return this;
    }

    public LoanApplicationBuilder WithTermMonths(int termMonths)
    {
        _termMonths = termMonths;
        return this;
    }

    public LoanApplicationBuilder WithRequestedAmount(decimal requestedAmount)
    {
        _requestedAmount = requestedAmount;
        return this;
    }

    public LoanApplicationBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public LoanApplicationBuilder WithIdempotencyKey(string idempotencyKey)
    {
        _idempotencyKey = idempotencyKey;
        return this;
    }

    public LoanApplicationBuilder WithSubmittedAt(DateTimeOffset submittedAt)
    {
        _submittedAt = submittedAt;
        return this;
    }

    public LoanApplicationBuilder WithApprovedAt(DateTimeOffset approvedAt)
    {
        _approvedAt = approvedAt;
        return this;
    }

    public LoanApplicationBuilder WithRejectedAt(DateTimeOffset rejectedAt)
    {
        _rejectedAt = rejectedAt;
        return this;
    }

    public LoanApplicationBuilder WithRejectionReason(string reason)
    {
        _rejectionReason = reason;
        return this;
    }

    public LoanApplication Build()
    {
        var application = GetValueOrThrow(
            LoanApplication.Create(
                borrowerId: _borrowerId,
                termMonths: _termMonths,
                requestedAmount: _requestedAmount,
                createdAt: _createdAt,
                idempotencyKey: _idempotencyKey),
            operation: "create loan application");

        switch (_targetState)
        {
            case TargetState.Draft:
                return application;

            case TargetState.Submitted:
                Submit(application);
                return application;

            case TargetState.Approved:
                Submit(application);
                Approve(application);
                return application;

            case TargetState.Rejected:
                Submit(application);
                Reject(application);
                return application;

            case TargetState.ContractCreated:
                Submit(application);
                Approve(application);

                EnsureSuccess(
                    application.MarkContractCreated(),
                    "mark loan application as contract created");

                return application;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(_targetState),
                    _targetState,
                    "Unsupported target state.");
        }
    }

    private void Submit(LoanApplication application)
    {
        // Вычисляем значение во время Build, чтобы порядок fluent-вызовов
        // не влиял на зависимые даты.
        var submittedAt = _submittedAt ?? _createdAt.AddHours(1);

        EnsureSuccess(
            application.Submit(submittedAt),
            "submit loan application");
    }

    private void Approve(LoanApplication application)
    {
        var submittedAt = application.SubmittedAt
            ?? throw new InvalidOperationException(
                "Application must be submitted before approval.");

        var approvedAt = _approvedAt ?? submittedAt.AddHours(1);

        EnsureSuccess(
            application.Approve(approvedAt),
            "approve loan application");
    }

    private void Reject(LoanApplication application)
    {
        var submittedAt = application.SubmittedAt
            ?? throw new InvalidOperationException(
                "Application must be submitted before rejection.");

        var rejectedAt = _rejectedAt ?? submittedAt.AddHours(1);

        EnsureSuccess(
            application.Reject(rejectedAt, _rejectionReason),
            "reject loan application");
    }

    private static T GetValueOrThrow<T>(
        Result<T> result,
        string operation)
    {
        if (result.IsFailed)
        {
            throw CreateSetupException(operation, result.Error);
        }

        return result.Value
            ?? throw new InvalidOperationException(
                $"Test setup failed to {operation}: result value is null.");
    }

    private static void EnsureSuccess(
        Result result,
        string operation)
    {
        if (result.IsFailed)
        {
            throw CreateSetupException(operation, result.Error);
        }
    }

    private static InvalidOperationException CreateSetupException(
        string operation,
        AppError? error)
    {
        var description = error is null
            ? "unknown error"
            : $"{error.Code}: {error.Message}";

        return new InvalidOperationException(
            $"Test setup failed to {operation}. {description}");
    }

    private enum TargetState
    {
        Draft,
        Submitted,
        Approved,
        Rejected,
        ContractCreated
    }
}