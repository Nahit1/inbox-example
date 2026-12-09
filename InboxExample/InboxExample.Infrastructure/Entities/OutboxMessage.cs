using System.Text.Json;

namespace InboxExample.Infrastructure.Entities;

public class OutboxMessage
{
    public Guid Id { get; private set; }
    public string Type { get; private set; } = default!;
    public string Payload { get; private set; } = default!;   // JSON
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }

    private OutboxMessage() { } // EF Core

    public static OutboxMessage From<TEvent>(TEvent @event) where TEvent : notnull => new()
    {
        Id = Guid.NewGuid(),
        Type = typeof(TEvent).Name,
        Payload = JsonSerializer.Serialize(@event),
        OccurredAt = DateTime.UtcNow
    };
}
