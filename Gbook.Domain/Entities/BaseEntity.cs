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
        // شناسه اصلی
        public int Id { get; set; }

        // وضعیت فعال یا غیرفعال
        public bool IsActive { get; set; } = true;

        // حذف منطقی / آرشیو
        public bool IsDeleted { get; set; } = false;

        // تاریخ ایجاد
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // تاریخ آخرین ویرایش
        public DateTime? UpdatedAt { get; set; }

        // تاریخ انتقال به آرشیو
        public DateTime? DeletedAt { get; set; }

        // کنترل تغییرات هم‌زمان
#nullable enable annotations
        public byte[]? RowVersion { get; set; }
#nullable restore annotations

        /*
         * سازگاری با کدهای قدیمی Gbook
         *
         * این ویژگی در دیتابیس ذخیره نمی‌شود.
         * وجود آن فقط برای جلوگیری از خطای کامپایل
         * در کدهای قدیمی است.
         *
         * مقدار آن هیچ مجوزی برای حذف فیزیکی ایجاد نمی‌کند.
         */
        [NotMapped]
        [Obsolete(
            "Physical deletion is disabled. Use logical deletion instead."
        )]
        public bool IsPermanentDeleted { get; set; } = false;
    }
}