namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductFeaturesViewModel
    {
        public int ProductId { get; set; }
        public string ProductTitle { get; set; }

        // فیلدهای اضافه شده برای صفحه‌بندی و جستجو
        public int CurrentPage { get; set; }
        public int PageCount { get; set; }
        public string SearchString { get; set; }
        public List<FeatureItemDto> Features { get; set; } = new List<FeatureItemDto>();
    }

    public class FeatureItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Value { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
