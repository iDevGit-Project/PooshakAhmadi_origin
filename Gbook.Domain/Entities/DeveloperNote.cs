using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public class DeveloperNote : BaseEntity
    {
        [Required(ErrorMessage = "وارد کردن عنوان الزامی است")]
        [MaxLength(200)]
        [Display(Name = "عنوان / دستور")]
        public string Title { get; set; }

        [Required(ErrorMessage = "وارد کردن توضیحات الزامی است")]
        [Display(Name = "توضیحات و کاربرد (فارسی)")]
        public string Description { get; set; }

        [Display(Name = "قطعه کد (Snippet)")]
#nullable enable annotations
        public string? CodeSnippet { get; set; } // Nullable است تا اگر فقط توضیح بود خطا ندهد
#nullable restore annotations
    }
}
