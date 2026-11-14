namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductListViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string CategoryName { get; set; }
        public string BrandName { get; set; } // اضافه شدن نام برند/ناشر
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }
        public string ImageUrl { get; set; }
        public bool IsDigital { get; set; } // برای نمایش یک بج (Badge) در لیست (مثلاً آیکون دانلود)
        public bool HasSpecialOffer { get; set; } // برای نمایش وضعیت داشتن پیشنهاد ویژه
    }
}
