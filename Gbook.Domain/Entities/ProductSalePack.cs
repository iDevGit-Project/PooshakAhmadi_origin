using Gbook.Domain.Entities;

namespace PooshakAhmadi.Domain.Entities;

public sealed class ProductSalePack : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ICollection<ProductSalePackComponent> Components { get; set; } = new List<ProductSalePackComponent>();
}

public sealed class ProductSalePackComponent
{
    public int ProductSalePackId { get; set; }
    public int ProductVariantId { get; set; }
    public ProductVariant ProductVariant { get; set; } = null!;
    public int Quantity { get; set; }
}

public sealed class OrderItemComponent
{
    public int OrderItemId { get; set; }
    public int ProductVariantId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public int WarehouseInventoryId { get; set; }
    public int Quantity { get; set; }
}
