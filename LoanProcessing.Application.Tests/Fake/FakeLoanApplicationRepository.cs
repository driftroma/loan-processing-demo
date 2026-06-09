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

    public Task<List<LoanApplication>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_items.Values.ToList());
    }

    public Task AddAsync(LoanApplication application,CancellationToken cancellationToken = default)
    {
        _items[application.Id] = application;
        return Task.CompletedTask;
    }
}