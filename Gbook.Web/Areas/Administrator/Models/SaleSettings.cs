using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed record SaleVariantView(int Id, string Sku, string Options, bool Active, decimal? WholesalePrice, string Version);
public sealed record SalePackView(int Id, string Title, decimal Price, bool Active, string Version, Dictionary<int, int> Quantities);
public sealed record ProductSalesView(int Id, string Title, bool RetailEnabled, int? WholesaleMinimum, string Version,
    IReadOnlyList<SaleVariantView> Variants, IReadOnlyList<SalePackView> Packs);
public sealed record CustomerSalesRow(int Id, string Code, string Name, bool Active, bool Approved, string Version);
public sealed record CustomerSalesView(string Search, int Page, bool HasNext, IReadOnlyList<CustomerSalesRow> Rows);

public sealed class ProductSalesInput
{
    public int Id { get; set; }
    public string Version { get; set; } = "";
    public bool RetailEnabled { get; set; }
    public int? WholesaleMinimum { get; set; }
    public List<SalePriceInput> Prices { get; set; } = [];
}

public sealed class SalePriceInput
{
    public int VariantId { get; set; }
    public string Version { get; set; } = "";
    public string? Price { get; set; }
}

public sealed class SalePackInput
{
    public int ProductId { get; set; }
    public int Id { get; set; }
    public string? Version { get; set; }
    [Required, StringLength(200)]
    public string Title { get; set; } = "";
    [Required]
    public string Price { get; set; } = "";
    public bool Active { get; set; }
    public List<SalePackQuantityInput> Quantities { get; set; } = [];
}

public sealed class SalePackQuantityInput
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}
