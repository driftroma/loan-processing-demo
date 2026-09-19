using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Tests.Fake.Repos;

internal sealed class FakeLoanApplicationRepository
    : ILoanApplicationRepository
{
    private readonly FakeLoanStore _store;

    /// <summary>
    /// Для изолированных тестов LoanApplicationHandler.
    /// </summary>
    public FakeLoanApplicationRepository()
        : this(new FakeLoanStore())
    {
    }

    /// <summary>
    /// Для тестов, в которых несколько репозиториев
    /// должны использовать одно общее хранилище.
    /// </summary>
    public FakeLoanApplicationRepository(
        FakeLoanStore store)
    {
        _store = store
            ?? throw new ArgumentNullException(nameof(store));
    }

    public IReadOnlyCollection<LoanApplication> Items =>
        _store.Applications.Values.ToArray();

    public Task<LoanApplication?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _store.Applications.TryGetValue(
            id,
            out var application);

        return Task.FromResult<LoanApplication?>(
            application);
    }

    public Task<IReadOnlyList<LoanApplication>> GetPageAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var skip = PaginationHelper.CalculateSkip(pageNumber, pageSize);
        IReadOnlyList<LoanApplication> applications =
            _store.Applications.Values
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToArray();

        return Task.FromResult(applications);
    }

    public Task AddAsync(
        LoanApplication application,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentNullException.ThrowIfNull(application);

        _store.Applications.Add(
            application.Id,
            application);

        return Task.CompletedTask;
    }

    public Task<int> CountAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(
            _store.Applications.Count);
    }

    public Task<LoanApplication?> GetByIdempotencyKeyAsync(
        Guid borrowerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var application = _store.Applications.Values
            .SingleOrDefault(x =>
                x.BorrowerId == borrowerId &&
                x.IdempotencyKey == idempotencyKey);

        return Task.FromResult(application);
    }
}