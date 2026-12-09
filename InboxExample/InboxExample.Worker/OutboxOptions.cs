namespace InboxExample.Worker;

public class OutboxOptions
{
    public int BatchSize { get; set; } = 20;
    public int PollingIntervalMs { get; set; } = 1000;
    public int MaxAttempts { get; set; } = 3;
}
