using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Tests.Fake;

public class FakeLoanContractRepository : ILoanContractRepository
{
    private readonly Dictionary<Guid, LoanContract> _items = new();

    public IReadOnlyCollection<LoanContract> Items => _items.Values.ToList();
    

    public Task<LoanContract?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        _items.TryGetValue(id, out var contract);
        return Task.FromResult(contract);
    }

    public Task<LoanContract?> GetByLoanApplicationIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existContract = _items.Values
            .FirstOrDefault(x => x.LoanApplicationId == id);
        return Task.FromResult(existContract);
    }

    public Task AddAsync(LoanContract loanContract,CancellationToken cancellationToken = default)
    {
        _items[loanContract.Id] = loanContract;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<LoanContract>> GetPageAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var result = _items.Values
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Task.FromResult<IReadOnlyCollection<LoanContract>>(result);
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_items.Count);
    }
}