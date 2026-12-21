#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs.Auth
{
    // 3. خروجی استاندارد برای تمام متدهای احراز هویت
    public class AuthResponseDto
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }

        // در صورت نیاز به بازگشت اطلاعات کاربر
        public int? UserId { get; set; }
    }
}
