using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class SiteSettingViewModel
    {
        // تب اول: اطلاعات پایه
        [Display(Name = "شماره تلفن پشتیبانی")]
#nullable enable annotations
        public string? SupportPhoneNumber { get; set; }
#nullable restore annotations

        [Display(Name = "لوگوی فروشگاه")]
        public IFormFile StoreLogo { get; set; }
#nullable enable annotations
        public string? CurrentStoreLogoPath { get; set; }
#nullable restore annotations

        // تب دوم: کپی‌رایت
        [Display(Name = "نام طراح و توسعه‌دهنده")]
#nullable enable annotations
        public string? DeveloperName { get; set; }
#nullable restore annotations

        [Display(Name = "نسخه فروشگاه")]
#nullable enable annotations
        public string? StoreVersion { get; set; }
#nullable restore annotations

        // تب سوم: نمادها
        [Display(Name = "تصویر جشنواره")]
        public IFormFile FestivalImage { get; set; }
#nullable enable annotations
        public string? CurrentFestivalImagePath { get; set; }
#nullable restore annotations

        [Display(Name = "تصویر اینماد")]
        public IFormFile EnamadImage { get; set; }
#nullable enable annotations
        public string? CurrentEnamadImagePath { get; set; }
#nullable restore annotations

        [Display(Name = "تصویر ساماندهی")]
        public IFormFile SamandehiImage { get; set; }
#nullable enable annotations
        public string? CurrentSamandehiImagePath { get; set; }
#nullable restore annotations
    }
}
