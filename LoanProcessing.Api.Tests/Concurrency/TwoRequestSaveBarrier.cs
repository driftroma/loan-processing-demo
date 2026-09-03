namespace LoanProcessing.Api.Tests.Concurrency;

internal sealed class TwoRequestSaveBarrier
{
    private const int Participants = 2;

    private readonly TaskCompletionSource<bool> _release =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _arrived;

    public int Arrived =>
        Volatile.Read(ref _arrived);

    public async Task SignalAndWaitAsync(
        CancellationToken cancellationToken)
    {
        var arrived =
            Interlocked.Increment(ref _arrived);

        if (arrived == Participants)
        {
            _release.TrySetResult(true);
        }
        else if (arrived > Participants)
        {
            throw new InvalidOperationException(
                "More than two SaveChanges calls reached the test barrier.");
        }

        /*
         * Timeout нужен, чтобы ошибка в handler
         * не привела к бесконечно зависшему тесту.
         */
        await _release.Task.WaitAsync(
            TimeSpan.FromSeconds(10),
            cancellationToken);
    }
}