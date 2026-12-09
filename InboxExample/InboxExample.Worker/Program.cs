using Confluent.Kafka;
using InboxExample.Infrastructure;
using InboxExample.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection("Outbox"));

builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Postgres")!);

builder.Services.AddSingleton<IProducer<string, string>>(_ =>
    new ProducerBuilder<string, string>(new ProducerConfig
    {
        BootstrapServers = builder.Configuration["Kafka:BootstrapServers"],
        Acks = Acks.All,
        EnableIdempotence = true,
        MessageTimeoutMs = 5000
    }).Build());

builder.Services.AddHostedService<OutboxRelayWorker>();

builder.Build().Run();
