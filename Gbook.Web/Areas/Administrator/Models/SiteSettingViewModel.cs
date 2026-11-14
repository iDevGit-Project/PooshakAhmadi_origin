using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class SiteSettingViewModel
    {
        // تب اول: اطلاعات پایه
        [Display(Name = "شماره تلفن پشتیبانی")]
        public string? SupportPhoneNumber { get; set; }

        [Display(Name = "لوگوی فروشگاه")]
        public IFormFile StoreLogo { get; set; }
        public string? CurrentStoreLogoPath { get; set; }

        // تب دوم: کپی‌رایت
        [Display(Name = "نام طراح و توسعه‌دهنده")]
        public string? DeveloperName { get; set; }

        [Display(Name = "نسخه فروشگاه")]
        public string? StoreVersion { get; set; }

        // تب سوم: نمادها
        [Display(Name = "تصویر جشنواره")]
        public IFormFile FestivalImage { get; set; }
        public string? CurrentFestivalImagePath { get; set; }

        [Display(Name = "تصویر اینماد")]
        public IFormFile EnamadImage { get; set; }
        public string? CurrentEnamadImagePath { get; set; }

        [Display(Name = "تصویر ساماندهی")]
        public IFormFile SamandehiImage { get; set; }
        public string? CurrentSamandehiImagePath { get; set; }
    }
}
