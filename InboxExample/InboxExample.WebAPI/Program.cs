using Microsoft.EntityFrameworkCore;
using InboxExample.Infrastructure;
using InboxExample.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Postgres")!);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Bekleyen migration'lari uygula (demo kolayligi; production'da pipeline'da calistirilir).
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers();

app.Run();
