using Gbook.Application.DTOs;
using Gbook.Application.DTOs.Auth;
using Gbook.Application.Interfaces.Services;
using Gbook.Domain.DTOs;
using Gbook.Domain.JWT;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Gbook.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("send-otp")]
        [AllowAnonymous]
        [EnableRateLimiting("OtpPolicy")]
        public async Task<IActionResult> SendOtp([FromBody] SendOtpDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.SendOtpAsync(request);

            if (!result.IsSuccess)
                return BadRequest(new { Message = result.Message });

            return Ok(new { Message = result.Message });
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var tokenResult = await _authService.VerifyOtpAsync(request);

            if (!tokenResult.IsSuccess)
                return Unauthorized(new { Message = tokenResult.Message });

            // صدور کوکی برای کاربران عادی
            await SignInUserWithCookieAsync(tokenResult.AccessToken, isPersistent: true, expiryDays: 7);

            return Ok(tokenResult);
        }

        [HttpPost("InitiateLogin")]
        [AllowAnonymous]
        [EnableRateLimiting("OtpPolicy")] // اعمال محدودیت درخواست
        public async Task<IActionResult> InitiateLogin([FromBody] AdminLoginStepOneRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.InitiateAdminLoginAsync(request);

            if (!result.IsSuccess)
                return Unauthorized(new { Message = result.ErrorMessage });

            return Ok(new
            {
                IsSuccess = true,
                UserId = result.Data.UserId,
                RequiresPassword = result.Data.RequiresPassword,
                Message = "کد تایید پیامک شد."
            });
        }

        [HttpPost("CompleteLogin")]
        [AllowAnonymous]
        public async Task<IActionResult> CompleteLogin([FromBody] AdminLoginStepTwoRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { Message = "اطلاعات ارسالی نامعتبر است." });

            var result = await _authService.CompleteAdminLoginAsync(request);

            if (result.IsSuccess && result.Data != null && !string.IsNullOrEmpty(result.Data.AccessToken))
            {
                // صدور کوکی برای ادمین/کاربر با توجه به RememberMe
                int expiryDays = request.RememberMe ? 30 : 1;
                await SignInUserWithCookieAsync(result.Data.AccessToken, isPersistent: true, expiryDays: expiryDays);

                return Ok(new
                {
                    IsSuccess = true,
                    Message = "با موفقیت وارد شدید.",
                    Data = result.Data
                });
            }

            return Unauthorized(new
            {
                IsSuccess = false,
                Message = result.ErrorMessage ?? "اطلاعات ورود نامعتبر است."
            });
        }

        [HttpPost("ResendAdminTwoFactor")]
        [AllowAnonymous]
        [EnableRateLimiting("OtpPolicy")]
        public async Task<IActionResult> ResendAdminTwoFactor([FromBody] ResendAdminTwoFactorDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { Message = "شناسه کاربر نامعتبر است." });

            var result = await _authService.ResendAdminTwoFactorCodeAsync(request.UserId);

            if (!result.IsSuccess)
                return BadRequest(new { Message = result.ErrorMessage ?? "خطا در ارسال مجدد کد." });

            return Ok(new { IsSuccess = true, Message = "کد تایید جدید با موفقیت برای شما پیامک شد." });
        }

        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken([FromBody] Application.DTOs.RefreshTokenRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var tokenResult = await _authService.RefreshTokenAsync(request.RefreshToken);

            if (!tokenResult.IsSuccess)
                return Unauthorized(new { Message = tokenResult.Message });

            return Ok(tokenResult);
        }

        [Authorize]
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            var userIdStr = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdStr, out int userId))
            {
                await _authService.RevokeUserTokensAsync(userId);
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Ok(new { Message = "با موفقیت خارج شدید." });
            }

            return BadRequest(new { Message = "خطا در شناسایی کاربر جاری." });
        }

        private async Task SignInUserWithCookieAsync(string accessToken, bool isPersistent, int expiryDays)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadJwtToken(accessToken);

                var identity = new ClaimsIdentity(jwtToken.Claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = isPersistent,
                    ExpiresUtc = isPersistent ? DateTimeOffset.UtcNow.AddDays(expiryDays) : (DateTimeOffset?)null
                };

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
            }
            catch
            {
                // لاگ کردن خطا در صورت نیاز
            }
        }

    }
}
    