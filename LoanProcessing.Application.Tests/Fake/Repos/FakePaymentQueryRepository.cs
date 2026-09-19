using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake.Repos;

public sealed class FakePaymentQueryRepository
    : IPaymentQueryRepository
{
    private readonly FakeLoanStore _store;

    public FakePaymentQueryRepository(FakeLoanStore store)
    {
        _store = store
                 ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        Guid loanContractId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _store.Contracts.TryGetValue(
            loanContractId,
            out var contract);

        var payment = contract?.Payments
            .SingleOrDefault(x =>
                x.IdempotencyKey == idempotencyKey);

        return Task.FromResult(payment);
    }
}