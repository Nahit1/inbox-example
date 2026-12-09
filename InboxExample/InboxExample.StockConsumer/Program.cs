using InboxExample.Infrastructure;
using InboxExample.StockConsumer;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Postgres")!);
builder.Services.AddHostedService<StockConsumerWorker>();

builder.Build().Run();
