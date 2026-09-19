using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake.Repos;

internal sealed class ScriptedPaymentQueryRepository
    : IPaymentQueryRepository
{
    private readonly Queue<Payment?> _results;

    public int CallCount { get; private set; }

    public ScriptedPaymentQueryRepository(
        params Payment?[] results)
    {
        _results = new Queue<Payment?>(results);
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        Guid loanContractId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        CallCount++;

        if (_results.Count == 0)
        {
            throw new InvalidOperationException(
                "No configured result for payment query.");
        }

        return Task.FromResult(_results.Dequeue());
    }
}