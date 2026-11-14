using Gbook.Domain.Entities;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductPropertyViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public List<ProductFeature> Features { get; set; }
    }
}
