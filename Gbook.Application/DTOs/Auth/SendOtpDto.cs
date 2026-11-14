using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs.Auth
{
    // 1. دریافت شماره موبایل (مرحله اول)
    public class SendOtpDto
    {
        [Required(ErrorMessage = "شماره موبایل الزامی است.")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "فرمت شماره موبایل معتبر نیست.")]
        public string Mobile { get; set; }
    }
}
