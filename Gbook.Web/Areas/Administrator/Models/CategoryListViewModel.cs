namespace Gbook.Web.Areas.Administrator.Models
{
    public class CategoryListViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Slug { get; set; } // برای URL های سئو شده
        public bool IsActive { get; set; }
        public int Depth { get; set; }

        // فیلد جدید برای تشخیص داشتن زیردسته
        public bool HasChildren { get; set; }
        
        // فیلد جدید برای تشخیص نمایش بیشتر از یک سطح در زیردسته
        public string RootCategoryName { get; set; }
        public string ParentCategoryName { get; set; } // نام دسته پدر (در صورت وجود)
    }
}
