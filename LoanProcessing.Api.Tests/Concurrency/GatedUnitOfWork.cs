using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;

namespace LoanProcessing.Api.Tests.Concurrency;


internal sealed class GatedUnitOfWork : IUnitOfWork
{
    private readonly IUnitOfWork _inner;
    private readonly TwoRequestSaveBarrier _barrier;

    public GatedUnitOfWork(
        IUnitOfWork inner,
        TwoRequestSaveBarrier barrier)
    {
        _inner = inner;
        _barrier = barrier;
    }

    public async Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _barrier.SignalAndWaitAsync(
            cancellationToken);

        return await _inner.SaveChangesAsync(
            cancellationToken);
    }
}