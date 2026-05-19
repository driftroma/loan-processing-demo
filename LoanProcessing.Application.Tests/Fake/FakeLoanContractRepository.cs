using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake;

public class FakeLoanContractRepository : ILoanContractRepository
{
    private readonly Dictionary<Guid, LoanContract> _items = new();

    public IReadOnlyCollection<LoanContract> Items => _items.Values.ToList();
    

    public Task<LoanContract?> GetByIdAsync(Guid id)
    {
        _items.TryGetValue(id, out var application);
        return Task.FromResult(application);
    }

    public Task AddAsync(LoanContract loanContract)
    {
        _items[loanContract.Id] = loanContract;
        return Task.CompletedTask;
    }
}