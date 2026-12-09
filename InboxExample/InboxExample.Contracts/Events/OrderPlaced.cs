namespace InboxExample.Contracts.Events;

// API'nin yayimladigi, consumer'larin dinledigi event. Iki taraf da bu sozlesmeyi kullanir.
public record OrderPlaced(
    Guid OrderId,
    string CustomerName,
    Guid ProductId,
    int Quantity,
    decimal TotalAmount,
    DateTime OccurredAt);
