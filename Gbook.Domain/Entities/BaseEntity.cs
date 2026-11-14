using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }

        // مدیریت حذف منطقی
        public bool IsDeleted { get; set; } = false;

        // مدیریت وضعیت فعال یا غیرفعال بودن
        public bool IsActive { get; set; } = true;

        // این پراپرتی در دیتابیس ساخته نمی‌شود و فقط برای کنترل حذف فیزیکی است
        [NotMapped]
        public bool IsPermanentDeleted { get; set; } = false;

        // ثبت زمان ایجاد و بروزرسانی برای لاگ‌گیری (اختیاری اما به شدت توصیه می‌شود)
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}
