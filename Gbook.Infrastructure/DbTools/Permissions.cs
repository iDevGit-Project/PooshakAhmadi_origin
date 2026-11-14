using Gbook.Infrastructure.Security;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Gbook.Infrastructure.DbTools
{
    public static class Permissions
    {
        public class PermissionDto
        {
            public string PolicyName { get; set; }  // مثال: Permissions.Products.Create
            public string DisplayName { get; set; } // مثال: ایجاد محصول جدید
            public string GroupName { get; set; }   // مثال: مدیریت محصولات
        }

        //  ماژول دسته بندی
        public static class Categories
        {
            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "مشاهده لیست دسته‌بندی‌ها")]
            public const string View = "Permissions.Categories.View";

            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "ایجاد دسته‌بندی جدید")]
            public const string Create = "Permissions.Categories.Create";

            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "ویرایش دسته‌بندی")]
            public const string Edit = "Permissions.Categories.Edit";

            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "حذف دسته‌بندی")]
            public const string Delete = "Permissions.Categories.Delete";

            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "دریافت تعداد آیتم های حذف شده")]
            public const string GetDeletedCount = "Permissions.Categories.GetDeletedCount";

            [Display(GroupName = "مدیریت دسته‌بندی‌ها", Name = "تغییر وضعیت (فعال/غیرفعال)")]
            public const string ToggleStatus = "Permissions.Categories.ToggleStatus";
        }

        //  ماژول محصولات
        public static class Products
        {
            [Display(GroupName = "مدیریت محصولات", Name = "مشاهده لیست محصولات", Description = "دسترسی به صفحه اصلی محصولات")]
            public const string Index = "Permissions.Products.Index";

            [Display(GroupName = "مدیریت محصولات", Name = "بارگذاری محصولات به صورت آژاکس")]
            public const string LoadTable = "Permissions.Products.LoadTable";

            [Display(GroupName = "مدیریت محصولات", Name = "ایجاد محصول جدید")]
            public const string Create = "Permissions.Products.Create";

            [Display(GroupName = "مدیریت محصولات", Name = "ویرایش محصول")]
            public const string Edit = "Permissions.Products.Edit";

            [Display(GroupName = "مدیریت محصولات", Name = " حذف محصول")]
            public const string Delete = "Permissions.Products.Delete";

            [Display(GroupName = "مدیریت محصولات", Name = " حذف فیزیکی محصول")]
            public const string HardDelete = "Permissions.Products.HardDelete";

            [Display(GroupName = "مدیریت محصولات", Name = " انتقال به زباله دان")]
            public const string Trash = "Permissions.Products.Trash";

            [Display(GroupName = "مدیریت محصولات", Name = "دریافت آیتم های حذف شده")]
            public const string GetDeletedCount = "Permissions.Products.GetDeletedCount";

            [Display(GroupName = "مدیریت محصولات", Name = "نمایش آیتم های حذف شده در زباله دان")]
            public const string GetDeletedProducts = "Permissions.Products.GetDeletedProducts";

            [Display(GroupName = "مدیریت محصولات", Name = " بازیابی اطلاعات از زباله دان")]
            public const string Restore = "Permissions.Products.Restore";

            [Display(GroupName = "مدیریت محصولات", Name = "تغییر وضعیت (فعال/غیرفعال)")]
            public const string ToggleStatus = "Permissions.Products.ToggleStatus";

            [Display(GroupName = "مدیریت محصولات", Name = "بازنگری محصول")]
            public const string ProductReview = "Permissions.Products.ProductReview";

        }

        //  ماژول برندها / انتشارات
        public static class Brands
        {
            [Display(GroupName = "مدیریت برندها", Name = "مشاهده لیست برندها")]
            public const string View = "Permissions.Brands.View";

            [Display(GroupName = "مدیریت برندها", Name = "افزودن یا ویرایش برند")]
            public const string AddOrEdit = "Permissions.Brands.AddOrEdit";

            [Display(GroupName = "مدیریت برندها", Name = "حذف برند")]
            public const string Delete = "Permissions.Brands.Delete";

            [Display(GroupName = "مدیریت برندها", Name = "تغییر وضعیت (فعال/غیرفعال)")]
            public const string ToggleStatus = "Permissions.Brands.ToggleStatus";

            [Display(GroupName = "مدیریت برندها", Name = "بازیابی اطلاعات حذف شده")]
            public const string Restore = "Permissions.Brands.Restore";

        }

        //  ماژول گالری تصاویر محصولات
        public static class ProductGalleries
        {
            [Display(GroupName = "مدیریت گالری محصولات", Name = "مشاهده گالری تصاویر محصول")]
            public const string View = "Permissions.ProductGalleries.View";

            [Display(GroupName = "مدیریت گالری محصولات", Name = "آپلود تصویر جدید")]
            public const string AddImage = "Permissions.ProductGalleries.AddImage";

            [Display(GroupName = "مدیریت گالری محصولات", Name = "حذف تصویر")]
            public const string DeleteImage = "Permissions.ProductGalleries.DeleteImage";

            [Display(GroupName = "مدیریت گالری محصولات", Name = "حذف تصویر انتخاب شده")]
            public const string DeleteSelectedImages = "Permissions.ProductGalleries.DeleteSelectedImages";

            [Display(GroupName = "مدیریت گالری محصولات", Name = "تنظیم به عنوان تصویر اصلی (کاور)")]
            public const string SetMainImage = "Permissions.ProductGalleries.SetMainImage";
        }

        //  ماژول ویژه گی های محصولات
        public static class ProductPropertyValue
        {
            [Display(GroupName = "مدیریت ویژگی‌های محصول", Name = "مشاهده لیست ویژگی‌های محصول")]
            public const string View = "Permissions.ProductPropertyValue.View";

            [Display(GroupName = "مدیریت ویژگی‌های محصول", Name = "افزودن ویژگی جدید")]
            public const string AddProperty = "Permissions.ProductPropertyValue.AddProperty";

            [Display(GroupName = "مدیریت ویژگی‌های محصول", Name = "ویرایش ویژگی")]
            public const string EditProperty = "Permissions.ProductPropertyValue.EditProperty";

            [Display(GroupName = "مدیریت ویژگی‌های محصول", Name = "حذف ویژگی")]
            public const string DeleteProperty = "Permissions.ProductPropertyValue.DeleteProperty";

            [Display(GroupName = "مدیریت ویژگی‌های محصول", Name = "تغییر وضعیت (فعال/غیرفعال)")]
            public const string ChangeStatusProperty = "Permissions.ProductPropertyValue.ChangeStatusProperty";
        }

        //  ماژول نقش ها و دسترسی ها
        public static class Roles
        {
            [DeveloperOnly]
            [Display(GroupName = "مدیریت نقش‌ها و دسترسی‌ها", Name = "مشاهده لیست نقش‌ها")]
            public const string View = "Permissions.Roles.View";

            [DeveloperOnly]
            [Display(GroupName = "مدیریت نقش‌ها و دسترسی‌ها", Name = "ایجاد نقش جدید")]
            public const string Create = "Permissions.Roles.Create";

            [DeveloperOnly]
            [Display(GroupName = "مدیریت نقش‌ها و دسترسی‌ها", Name = "ویرایش نقش")]
            public const string Edit = "Permissions.Roles.Edit";

            [DeveloperOnly]
            [Display(GroupName = "مدیریت نقش‌ها و دسترسی‌ها", Name = "حذف نقش")]
            public const string Delete = "Permissions.Roles.Delete";

            [DeveloperOnly]
            [Display(GroupName = "مدیریت نقش‌ها و دسترسی‌ها", Name = "تخصیص و مدیریت دسترسی‌ها")]
            public const string ManagePermissions = "Permissions.Roles.ManagePermissions";
        }

        //  ماژول اسلایدر
        public static class Sliders
        {
            [Display(GroupName = "مدیریت اسلایدرها", Name = "مشاهده لیست اسلایدرها")]
            public const string View = "Permissions.Sliders.View";

            [Display(GroupName = "مدیریت اسلایدرها", Name = "افزودن یا ویرایش اسلایدر")]
            public const string AddOrEdit = "Permissions.Sliders.AddOrEdit";

            [Display(GroupName = "مدیریت اسلایدرها", Name = "بازیابی اسلایدر")]
            public const string Restore = "Permissions.Sliders.Restore";

            [Display(GroupName = "مدیریت اسلایدرها", Name = "حذف اسلایدر")]
            public const string Delete = "Permissions.Sliders.Delete";

            [Display(GroupName = "مدیریت اسلایدرها", Name = "تغییر وضعیت (فعال/غیرفعال)")]
            public const string ToggleStatus = "Permissions.Sliders.ToggleStatus";
        }

        //  ماژول یادداشت‌های توسعه‌دهنده
        public static class DeveloperNotes
        {
            [Display(Name = "مشاهده یادداشت‌های توسعه‌دهنده")]
            [DeveloperOnly] // این اتریبیوت بسیار مهم است
            public const string Index = "Permissions.DeveloperNotes.Index";

            [Display(Name = "مدیریت یادداشت‌ها")]
            [DeveloperOnly]
            public const string Manage = "Permissions.DeveloperNotes.Manage";
        }

        //  ماژول یادداشت‌های توسعه‌دهنده
        public static class DeveloperDatabaseManagement
        {
            [Display(Name = "مشاهده اطلاعات فایل بکاپ")]
            [DeveloperOnly] // این اتریبیوت بسیار مهم است
            public const string Index = "Permissions.DeveloperDatabaseManagement.Index";

            [Display(Name = "ساخت فایل پایگاه داده در مسیر مشخص")]
            [DeveloperOnly]
            public const string GenerateBackup = "Permissions.DeveloperDatabaseManagement.GenerateBackup";
        }

        /// <summary>
        /// استخراج خودکار دسترسی‌ها بر اساس سطح کاربر
        /// </summary>
        /// <param name="isDeveloper">آیا کاربر فعلی دولوپر است؟</param>
        public static List<PermissionDto> GenerateAllPermissions(bool isDeveloper)
        {
            var permissions = new List<PermissionDto>();
            var modules = typeof(Permissions).GetNestedTypes();

            foreach (var module in modules)
            {
                var fields = module.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                                   .Where(fi => fi.IsLiteral && !fi.IsInitOnly && fi.FieldType == typeof(string));

                foreach (var field in fields)
                {
                    // ---- بخش جدید اضافه شده ----
                    // بررسی اینکه آیا این فیلد اتریبیوت DeveloperOnly دارد یا خیر
                    bool isDeveloperOnly = field.GetCustomAttribute<DeveloperOnlyAttribute>() != null;

                    // اگر دسترسی فقط برای دولوپر است و کاربر فعلی دولوپر نیست، از آن رد شو
                    if (isDeveloperOnly && !isDeveloper)
                    {
                        continue;
                    }
                    // -----------------------------

                    var policyValue = field.GetValue(null)?.ToString();

                    if (string.IsNullOrWhiteSpace(policyValue))
                        continue;

                    var displayAttribute = field.GetCustomAttribute<DisplayAttribute>();

                    string displayName = displayAttribute?.Name ?? field.Name;
                    string groupName = displayAttribute?.GroupName ?? module.Name;

                    permissions.Add(new PermissionDto
                    {
                        PolicyName = policyValue,
                        DisplayName = displayName,
                        GroupName = groupName
                    });
                }
            }

            return permissions;
        }
    }
}
