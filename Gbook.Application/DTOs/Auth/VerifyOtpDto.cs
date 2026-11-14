using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs.Auth
{
    // 2. دریافت شماره موبایل و کد تایید (مرحله دوم)
    public class VerifyOtpDto
    {
        [Required(ErrorMessage = "شماره موبایل الزامی است.")]
        public string Mobile { get; set; }

        [Required(ErrorMessage = "کد تایید الزامی است.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "کد تایید باید ۶ رقم باشد.")]
        public string Code { get; set; }

        public bool RememberMe { get; set; }
    }
}
