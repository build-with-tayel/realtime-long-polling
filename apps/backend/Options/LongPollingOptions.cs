namespace OrderTracker.Options;

public sealed class LongPollingOptions
{
    public const string SectionName = "LongPolling";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(25);
}
