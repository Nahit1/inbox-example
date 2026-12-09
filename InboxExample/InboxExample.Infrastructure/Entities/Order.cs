namespace InboxExample.Infrastructure.Entities;

public class Order
{
    public Guid Id { get; private set; }
    public string CustomerName { get; private set; } = default!;
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Order() { } // EF Core

    public static Order Create(string customerName, Guid productId, int quantity, decimal totalAmount) => new()
    {
        Id = Guid.NewGuid(),
        CustomerName = customerName,
        ProductId = productId,
        Quantity = quantity,
        TotalAmount = totalAmount,
        CreatedAt = DateTime.UtcNow
    };
}
