using System;

namespace Gbook.Domain.Entities;

public sealed class ProductFestivalPeriod : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Percentage { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
}
