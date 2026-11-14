using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public class RefreshToken : BaseEntity // اضافه شدن ارث‌بری
    {
        public int UserId { get; set; }
        public string Token { get; set; }
        public DateTime ExpiryDate { get; set; }
        public bool IsRevoked { get; set; } // در صورت خروج کاربر یا تشخیص سرقت توکن، True می‌شود

        // Navigation Property (بسیار مهم برای ارتباط با Entity Framework)
        public ApplicationUser User { get; set; }
    }
}
