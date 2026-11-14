using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs
{
    public class UpdateProfileDto
    {
        [Required(ErrorMessage = "وارد کردن نام الزامی است.")]
        [MaxLength(500, ErrorMessage = "نام نمی‌تواند بیشتر از 500 کاراکتر باشد.")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "وارد کردن نام خانوادگی الزامی است.")]
        [MaxLength(500, ErrorMessage = "نام خانوادگی نمی‌تواند بیشتر از 500 کاراکتر باشد.")]
        public string LastName { get; set; }

        // این فیلد برای هماهنگی با فرم ویرایش اضافه شد
        [Required(ErrorMessage = "وارد کردن ایمیل الزامی است.")]
        [EmailAddress(ErrorMessage = "فرمت ایمیل وارد شده صحیح نیست.")]
        public string Email { get; set; }
    }
}
