namespace Gbook.Web.Areas.Administrator.Models
{
    public sealed class VariantRow
    {
        public int Id { get; set; }

        public string SKU { get; set; } = "";

        public string Color { get; set; } = "";

        public string Size { get; set; } = "";

        public decimal Price { get; set; }

        public decimal? DiscountedPrice { get; set; }

        public int AvailableStock { get; set; }

        public bool IsDefault { get; set; }
    }
}