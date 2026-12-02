namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductListViewModel
    {
        // ==========================================
        // Product Information
        // ==========================================

        public int Id { get; set; }

        public string Title { get; set; }

        public string CategoryName { get; set; }

        public string BrandName { get; set; }

        public decimal Price { get; set; }

        public bool IsActive { get; set; }

        public string ImageUrl { get; set; }

        public bool IsDigital { get; set; }

        public bool HasSpecialOffer { get; set; }


        // ==========================================
        // Legacy Product Stock
        // ==========================================

        // موجودی ثبت‌شده در مدل اصلی محصول.
        //
        // برای حفظ سازگاری با بخش‌های قبلی
        // پروژه، این ویژگی حذف نمی‌شود.

        public int Stock { get; set; }


        // ==========================================
        // Product Variants
        // ==========================================

        // مشخص می‌کند محصول دارای تنوع
        // مانند رنگ و سایز است یا خیر.

        public bool HasVariants { get; set; }


        // ==========================================
        // Central Warehouse Inventory
        // ==========================================

        // مجموع موجودی واقعی تنوع‌های محصول
        // در انبارهای واجد شرایط.

        public int? CentralStock { get; set; }


        // مجموع موجودی رزروشده تنوع‌های محصول
        // در انبارهای واجد شرایط.

        public int? CentralReservedStock { get; set; }


        // مجموع موجودی آزاد از رزرو.
        //
        // این مقدار صرفاً برای نمایش
        // وضعیت موجودی در داشبورد است.
        //
        // مجازبودن فروش باید جداگانه
        // بررسی شود.

        public int? CentralAvailableStock { get; set; }
    }
}
