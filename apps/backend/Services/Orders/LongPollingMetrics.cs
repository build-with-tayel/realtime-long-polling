namespace OrderTracker.Services.Orders;

public sealed class LongPollingMetrics
{
    private readonly ILogger<LongPollingMetrics> _logger;
    private long _activeWaits;
    private long _cancelledWaits;
    private long _completedUpdates;
    private long _timedOutWaits;

    public LongPollingMetrics(ILogger<LongPollingMetrics> logger)
    {
        _logger = logger;
    }

    public long ActiveWaits => Interlocked.Read(ref _activeWaits);

    public long CancelledWaits => Interlocked.Read(ref _cancelledWaits);

    public long CompletedUpdates => Interlocked.Read(ref _completedUpdates);

    public long TimedOutWaits => Interlocked.Read(ref _timedOutWaits);

    public void WaitStarted() => Interlocked.Increment(ref _activeWaits);

    public void WaitEnded(LongPollingOutcome outcome)
    {
        switch (outcome)
        {
            case LongPollingOutcome.Updated:
                Interlocked.Increment(ref _completedUpdates);
                break;
            case LongPollingOutcome.TimedOut:
                Interlocked.Increment(ref _timedOutWaits);
                break;
            case LongPollingOutcome.Cancelled:
                Interlocked.Increment(ref _cancelledWaits);
                break;
            case LongPollingOutcome.Failed:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null);
        }

        long activeWaits = Interlocked.Decrement(ref _activeWaits);

        _logger.LogInformation(
            "Long poll finished with {Outcome}. Active: {ActiveWaits}; updates: {CompletedUpdates}; timeouts: {TimedOutWaits}; cancelled: {CancelledWaits}.",
            outcome,
            activeWaits,
            CompletedUpdates,
            TimedOutWaits,
            CancelledWaits);
    }
}

public enum LongPollingOutcome
{
    Updated,
    TimedOut,
    Cancelled,
    Failed
}
