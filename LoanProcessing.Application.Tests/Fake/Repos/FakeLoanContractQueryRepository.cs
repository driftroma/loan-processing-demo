using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Snapshots;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake.Repos;


public sealed class FakeLoanContractQueryRepository
    : ILoanContractQueryRepository
{
    private readonly FakeLoanStore _store;

    public FakeLoanContractQueryRepository(FakeLoanStore store)
    {
        _store = store;
    }

    public IReadOnlyCollection<LoanContract> Items =>
        _store.Contracts.Values.ToArray();
    

    public Task<LoanContractCreationSnapshot?> GetByApplicationIdAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        var contract = _store.Contracts
            .Values.SingleOrDefault(x => x.LoanApplicationId == applicationId);
        LoanContractCreationSnapshot? snapshot =
            contract is null
                ? null
                : new LoanContractCreationSnapshot(
                    contract.Id,
                    contract.LoanApplicationId,
                    contract.StartDate);

        return Task.FromResult(snapshot);
    }
}