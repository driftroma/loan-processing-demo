using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake;

public sealed class FakeLoanContractRepository
    : ILoanContractRepository
{
    private readonly FakeLoanStore _store;

    public FakeLoanContractRepository(FakeLoanStore store)
    {
        _store = store;
    }

    public IReadOnlyCollection<LoanContract> Items =>
        _store.Contracts.Values.ToArray();

    public Task<LoanContract?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _store.Contracts.TryGetValue(id, out var contract);

        return Task.FromResult<LoanContract?>(contract);
    }

    public Task<bool> ExistsByLoanApplicationIdAsync(
        Guid loanApplicationId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var exists = _store.Contracts.Values
            .Any(x => x.LoanApplicationId == loanApplicationId);

        return Task.FromResult(exists);
    }

    public Task AddAsync(
        LoanContract loanContract,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _store.Contracts.Add(
            loanContract.Id,
            loanContract);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<LoanContract>> GetPageAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var skip = PaginationHelper.CalculateSkip(pageNumber, pageSize);
        var contracts = _store.Contracts.Values
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<LoanContract>>(
            contracts);
    }

    public Task<int> GetCountAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_store.Contracts.Count);
    }
}