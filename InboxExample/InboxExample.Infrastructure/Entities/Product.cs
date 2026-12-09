namespace InboxExample.Infrastructure.Entities;

public class Product
{
    // Demo icin seed edilen urun. .http dosyasindaki istek bu id'yi kullanir.
    public static readonly Guid DemoProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public int Stock { get; set; }
}
