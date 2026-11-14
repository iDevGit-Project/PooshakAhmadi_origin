using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    // ۱. مدل برای نمایش لیست نقش‌ها
    public class RoleViewModel
    {
        public string Id { get; set; }

        [Display(Name = "نام سیستمی")]
        public string Name { get; set; }

        [Display(Name = "عنوان نقش (فارسی)")]
        public string DisplayName { get; set; }
    }

    public class UserProfileViewModel
    {
        [Display(Name = "تصویر پروفایل فعلی")]
        public string CurrentProfileImagePath { get; set; }

        [Display(Name = "آپلود تصویر جدید")]
        public IFormFile ProfileImage { get; set; }
    }

    public class RoleManagementPageViewModel
    {
        // این برای نمایش جدول نقش‌هاست
        public IEnumerable<RoleViewModel> Roles { get; set; }

        // این برای نمایش عکس کاربر در بالای صفحه است
        public UserProfileViewModel UserProfile { get; set; }
    }

    // ۲. مدل برای ایجاد نقش جدید
    public class CreateRoleViewModel
    {
        [Display(Name = "نام سیستمی (انگلیسی و بدون فاصله)")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        public string Name { get; set; }

        [Display(Name = "عنوان نقش (فارسی)")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        public string DisplayName { get; set; }
    }

    // ۳. مدل برای ویرایش نقش موجود
    public class EditRoleViewModel
    {
        public string Id { get; set; }

        //[Required(ErrorMessage = "نام سیستمی نقش (انگلیسی) الزامی است.")]
        [Display(Name = "نام سیستمی (انگلیسی)")]
        public string Name { get; set; }

        //[Required(ErrorMessage = "نام نمایشی نقش (فارسی) الزامی است.")]
        [Display(Name = "نام نمایشی (فارسی)")]
        public string DisplayName { get; set; }
    }

    //4. مدیریت وضعیت چک‌باکس‌ها در سیستم
    public class RoleClaimViewModel
    {
        public string Type { get; set; }
        public string Value { get; set; }
        public string DisplayName { get; set; } // نام نمایشی فارسی
        public string GroupName { get; set; } // گروه دسترسی
        public bool Selected { get; set; }
    }

    public class ManagePermissionsViewModel
    {
        public string RoleId { get; set; }
        public string RoleName { get; set; }
        public string RoleDisplayName { get; set; } // برای نمایش نام فارسی در هدر
        public IList<RoleClaimViewModel> RoleClaims { get; set; }
    }
}
