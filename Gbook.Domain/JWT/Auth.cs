using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.JWT
{
    // خروجی سرویس احراز هویت
    public class AuthResultDto
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
    }

    // ورود با نام کاربری و کلمه عبور
    public class LoginWithPasswordDto
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    // ورود با شماره موبایل (معمولاً همراه با کد OTP)
    public class LoginWithMobileDto
    {
        public string PhoneNumber { get; set; }
        public string OtpCode { get; set; } // کد تایید پیامک شده
    }

    // درخواست تمدید توکن
    public class RefreshTokenRequestDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
    }
}
