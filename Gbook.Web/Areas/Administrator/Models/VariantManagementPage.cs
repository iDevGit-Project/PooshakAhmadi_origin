namespace Gbook.Web.Areas.Administrator.Models
{
    public sealed class VariantManagementPage
    {
        public int ProductId { get; set; }

        public string ProductTitle { get; set; } = "";

        public bool ProductActive { get; set; }

        public CreateVariantInput Input { get; set; } = new();

        public List<VariantRow> Variants { get; set; } = new();
    }
}