using Microsoft.EntityFrameworkCore;
using InboxExample.Infrastructure.Entities;

namespace InboxExample.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(b =>
        {
            b.ToTable("orders");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.CustomerName).HasColumnName("customer_name").HasMaxLength(200).IsRequired();
            b.Property(x => x.ProductId).HasColumnName("product_id");
            b.Property(x => x.Quantity).HasColumnName("quantity");
            b.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(18, 2);
            b.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("outbox_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.Type).HasColumnName("type").HasMaxLength(200).IsRequired();
            b.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            b.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            b.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            b.Property(x => x.Attempts).HasColumnName("attempts");
            b.Property(x => x.LastError).HasColumnName("last_error");

            // Relay sadece bekleyen mesajlari okur: partial index
            b.HasIndex(x => x.OccurredAt)
                .HasDatabaseName("ix_outbox_pending")
                .HasFilter("processed_at IS NULL");
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.ToTable("products");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            b.Property(x => x.Stock).HasColumnName("stock");

            b.HasData(new Product { Id = Product.DemoProductId, Name = "Demo Urun", Stock = 10 });
        });

        modelBuilder.Entity<InboxMessage>(b =>
        {
            b.ToTable("inbox_messages");
            b.HasKey(x => new { x.MessageId, x.Consumer });
            b.Property(x => x.MessageId).HasColumnName("message_id");
            b.Property(x => x.Consumer).HasColumnName("consumer").HasMaxLength(100);
            b.Property(x => x.ReceivedAt).HasColumnName("received_at");
        });
    }
}
