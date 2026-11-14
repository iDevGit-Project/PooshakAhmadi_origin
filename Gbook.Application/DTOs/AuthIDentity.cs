using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs
{
    //public class SendOtpRequestDto
    //{
    //    [Required(ErrorMessage = "شماره موبایل الزامی است.")]
    //    [RegularExpression(@"^09\d{9}$", ErrorMessage = "فرمت شماره موبایل معتبر نیست.")]
    //    public string Mobile { get; set; }
    //}

    public class VerifyOtpRequestDto
    {
        [Required(ErrorMessage = "شماره موبایل الزامی است.")]
        public string Mobile { get; set; }

        [Required(ErrorMessage = "کد تایید الزامی است.")]
        [StringLength(5, MinimumLength = 5, ErrorMessage = "کد تایید باید 5 رقم باشد.")]
        public string Code { get; set; }
    }

    public class RefreshTokenRequestDto
    {
        [Required(ErrorMessage = "توکن تازه‌سازی (Refresh Token) الزامی است.")]
        public string RefreshToken { get; set; }
    }

    // کلاس پایه برای نتیجه عملیات
    public class AuthResultDto
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }

        public static AuthResultDto Success(string message = "") => new AuthResultDto { IsSuccess = true, Message = message };
        public static AuthResultDto Failure(string error) => new AuthResultDto { IsSuccess = false, Message = error };
    }

    // کلاسی که توکن‌ها را برمی‌گرداند و از AuthResultDto ارث‌بری می‌کند
    public class TokenResponseDto : AuthResultDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public int UserId { get; set; }
    }

    public class ForgotPasswordRequestDto
    {
        [Required(ErrorMessage = "شماره موبایل الزامی است.")]
        public string UserName { get; set; }
    }

    public class ResetPasswordRequestDto
    {
        [Required(ErrorMessage = "نام کاربری الزامی است.")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "کد تایید الزامی است.")]
        public string ResetCode { get; set; } // کدی که به کاربر ارسال شده است

        [Required(ErrorMessage = "رمز عبور جدید الزامی است.")]
        [MinLength(6, ErrorMessage = "رمز عبور باید حداقل ۶ کاراکتر و ترکیبی باشد.")]
        public string NewPassword { get; set; }
    }
}
