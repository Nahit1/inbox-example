using System.Text;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using InboxExample.Infrastructure.Data;

namespace InboxExample.Worker;

public class OutboxRelayWorker(
    IServiceScopeFactory scopeFactory,
    IProducer<string, string> producer,
    IOptions<OutboxOptions> options,
    ILogger<OutboxRelayWorker> logger) : BackgroundService
{
    private readonly OutboxOptions _options = options.Value;
    private readonly string _workerId = Environment.MachineName;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        logger.LogInformation("[{Worker}] Outbox relay basladi", _workerId);

        while (!ct.IsCancellationRequested)
        {
            int handled;
            try
            {
                handled = await ProcessBatchAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "[{Worker}] Batch islenemedi", _workerId);
                handled = 0;
            }

            if (handled == 0)
                await Task.Delay(_options.PollingIntervalMs, ct);
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var messages = await db.OutboxMessages
            .FromSql($"""
                SELECT *
                FROM outbox_messages
                WHERE processed_at IS NULL
                  AND attempts < {_options.MaxAttempts}
                ORDER BY occurred_at
                LIMIT {_options.BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        if (messages.Count == 0)
        {
            await transaction.CommitAsync(ct);
            return 0;
        }

        logger.LogInformation("[{Worker}] {Count} mesaj kilitlendi: {Ids}",
            _workerId, messages.Count, string.Join(", ", messages.Select(m => m.Id)));

        foreach (var message in messages)
        {
            try
            {
                await producer.ProduceAsync(
                    ToTopic(message.Type),
                    new Message<string, string>
                    {
                        Key = message.Id.ToString(),
                        Value = message.Payload,
                        // Consumer'lar inbox icin bu id'yi kullanir. Ayni mesaj tekrar gonderilse de id degismez.
                        Headers = new Headers { { "message-id", Encoding.UTF8.GetBytes(message.Id.ToString()) } }
                    },
                    ct);

                message.ProcessedAt = DateTime.UtcNow;
                logger.LogInformation("[{Worker}] {Id} gonderildi -> {Topic}",
                    _workerId, message.Id, ToTopic(message.Type));
            }
            catch (ProduceException<string, string> ex) when (IsBrokerUnavailable(ex.Error))
            {
                logger.LogWarning("[{Worker}] Kafka'ya ulasilamiyor ({Reason}). Kalan mesajlar bekletiliyor.",
                    _workerId, ex.Error.Reason);
                break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                message.LastError = ex.Message;
                logger.LogWarning("[{Worker}] {Id} gonderilemedi (deneme {Attempt}/{Max}): {Error}",
                    _workerId, message.Id, message.Attempts, _options.MaxAttempts, ex.Message);
            }
        }

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return messages.Count;
    }

    private static bool IsBrokerUnavailable(Error error) => error.Code is
        ErrorCode.Local_MsgTimedOut or
        ErrorCode.Local_Transport or
        ErrorCode.Local_AllBrokersDown;

    // OrderPlaced -> order-placed
    private static string ToTopic(string type) =>
        string.Concat(type.Select((c, i) => i > 0 && char.IsUpper(c) ? "-" + char.ToLower(c) : char.ToLower(c).ToString()));
}
