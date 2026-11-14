using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    //۱. موجودیت‌های پایه و کاربران (Users)
    public class ApplicationUser : IdentityUser<int>
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public bool IsActive { get; set; }
        public DateTime RegisterDate { get; set; } = DateTime.Now;
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }
        public string? TwoFactorCode { get; set; }
        public DateTime? TwoFactorCodeExpiry { get; set; }
        // --- فیلد اضافه‌شده برای تصویر پروفایل ---
        public string? ProfileImage { get; set; }

        // روابط
        public ICollection<RefreshToken> RefreshTokens { get; set; }
        public ICollection<OtpCode> OtpCodes { get; set; }
        public ICollection<Order> Orders { get; set; }
        public ICollection<ProductReview> Reviews { get; set; }
    }
}
