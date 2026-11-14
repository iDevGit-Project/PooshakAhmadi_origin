using Gbook.Domain.Entities;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductGalleryViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } // برای نمایش نام محصول در هدر صفحه
        public IEnumerable<ProductImage> GalleryImages { get; set; }
    }
}
