namespace InboxExample.Infrastructure.Entities;

// Bir consumer'in isledigi her mesajin izi.
// (MessageId, Consumer) primary key oldugu icin ayni mesaj ayni consumer'a ikinci kez yazilamaz.
public class InboxMessage
{
    public Guid MessageId { get; set; }
    public string Consumer { get; set; } = default!;
    public DateTime ReceivedAt { get; set; }
}
