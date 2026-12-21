namespace Gbook.Domain.Entities;

public sealed class ShippingMethod : BaseEntity
{
    public string Name { get; set; } = "";
    public int DisplayOrder { get; set; }
}
