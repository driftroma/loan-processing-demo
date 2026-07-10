using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Tests.Fake;

public class FakeLoanApplicationRepository : ILoanApplicationRepository
{
    private readonly Dictionary<Guid, LoanApplication> _items = new();

    public IReadOnlyCollection<LoanApplication> Items => _items.Values.ToList();
    public Task<LoanApplication?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        _items.TryGetValue(id, out var application);
        return Task.FromResult(application);
    }

    public Task<IReadOnlyList<LoanApplication>> GetPageAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<LoanApplication> result = _items.Values
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return  Task.FromResult(result);
    }

    public Task AddAsync(LoanApplication application,CancellationToken cancellationToken = default)
    {
        _items[application.Id] = application;
        return Task.CompletedTask;
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_items.Count);
    }

    public Task<LoanApplication?> GetByIdempotencyKeyAsync(Guid borrowerId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var result = _items.Values.FirstOrDefault(x => x.BorrowerId == borrowerId && x.IdempotencyKey == idempotencyKey);
        return Task.FromResult(result);
    }
}