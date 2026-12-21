#nullable enable annotations
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs.Auth
{
    public class AdminLoginStepTwoRequestDto
    {
        [Required]
        public int UserId { get; set; }

        // رمز عبور برای نقش‌های مدیریتی الزامی و برای کاربران عادی می‌تواند خالی باشد
        public string? Password { get; set; }

        [Required(ErrorMessage = "کد تایید الزامی است.")]
        public string Code { get; set; }

        public bool RememberMe { get; set; }
    }
}
