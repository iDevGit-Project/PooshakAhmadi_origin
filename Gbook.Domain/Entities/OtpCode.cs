using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public class OtpCode : BaseEntity
    {
        // شماره موبایل (برای زمانی که کاربر هنوز ثبت نام نکرده است ضروری است)
        public string MobileNumber { get; set; }
        public string Code { get; set; }
        public DateTime ExpirationDate { get; set; }
        public bool IsUsed { get; set; }
        public int RequestCount { get; set; } // برای جلوگیری از ارسال بیش از حد پیامک (Rate Limiting)

        // کلید خارجی به کاربر (Nullable است تا در زمان ثبت‌نام اولیه که کاربر هنوز Id ندارد، خطا ندهد)
        public int? UserId { get; set; }

        // Navigation Property برای ارتباط با Entity Framework
        public ApplicationUser User { get; set; }
    }
}
