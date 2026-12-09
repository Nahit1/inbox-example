using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using InboxExample.Contracts.Events;
using InboxExample.Infrastructure.Data;
using InboxExample.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InboxExample.StockConsumer;

public class StockConsumerWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<StockConsumerWorker> logger) : BackgroundService
{
    private const string ConsumerName = "stock-service";
    private readonly string _workerId = Environment.MachineName;

    protected override Task ExecuteAsync(CancellationToken ct) => Task.Run(() => RunAsync(ct), ct);

    private async Task RunAsync(CancellationToken ct)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            GroupId = ConsumerName,
            EnableAutoCommit = false, 
            AutoOffsetReset = AutoOffsetReset.Earliest
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(configuration["Kafka:Topic"] ?? "order-placed");
        logger.LogInformation("[{Worker}] Stok consumer basladi", _workerId);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.Consume(ct);

                try
                {
                    await HandleAsync(result, ct);

                    consumer.Commit(result);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "[{Worker}] Mesaj islenemedi, tekrar denenecek", _workerId);
                    consumer.Seek(result.TopicPartitionOffset);   // ayni mesaja geri don
                    await Task.Delay(1000, ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // uygulama kapaniyor
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task HandleAsync(ConsumeResult<string, string> result, CancellationToken ct)
    {
        var messageId = GetMessageId(result);
        var @event = JsonSerializer.Deserialize<OrderPlaced>(result.Message.Value)
                     ?? throw new InvalidOperationException("Mesaj okunamadi");

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

       
        db.InboxMessages.Add(new InboxMessage
        {
            MessageId = messageId,
            Consumer = ConsumerName,
            ReceivedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(ct);
            logger.LogInformation("[{Worker}] {Id} zaten islendi, atlaniyor", _workerId, messageId);
            return;
        }
        
        await db.Products
            .Where(p => p.Id == @event.ProductId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - @event.Quantity), ct);

        logger.LogInformation("[{Worker}] {Id} islendi: siparis {OrderId}, stok -{Quantity}",
            _workerId, messageId, @event.OrderId, @event.Quantity);

        await transaction.CommitAsync(ct);
    }

    private static Guid GetMessageId(ConsumeResult<string, string> result)
    {
        if (result.Message.Headers is null ||
            !result.Message.Headers.TryGetLastBytes("message-id", out var bytes))
            throw new InvalidOperationException("Mesajda message-id header'i yok");

        return Guid.Parse(Encoding.UTF8.GetString(bytes));
    }
}
