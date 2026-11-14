using Gbook.Application.DTOs;
using Gbook.Application.DTOs.Auth;
using Gbook.Application.Helpers;
using Gbook.Domain.Common;
using Gbook.Domain.DTOs;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.Interfaces.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ISmsService _smsService;
        private readonly IConfiguration _configuration;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IUnitOfWork uow,
            IConfiguration configuration,
            ISmsService smsService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            ILogger<AuthService> logger)
        {
            _unitOfWork = uow;
            _configuration = configuration;
            _userManager = userManager;
            _smsService = smsService;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        public async Task<AuthResponseDto> SendOtpAsync(SendOtpDto dto)
        {
            var user = await _userManager.FindByNameAsync(dto.Mobile);

            if (user != null)
            {
                if (!user.IsActive)
                {
                    return new AuthResponseDto { IsSuccess = false, Message = "حساب کاربری شما غیرفعال شده است." };
                }

                var userRoles = await _userManager.GetRolesAsync(user);
                // [اصلاح شده]: استفاده از SystemRoles
                if (userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer))
                {
                    return new AuthResponseDto { IsSuccess = false, Message = "ورود مدیران از طریق رمز یکبار مصرف مجاز نیست. لطفاً از طریق پنل مدیریت و با کلمه عبور وارد شوید." };
                }
            }

            var random = new Random();
            var code = random.Next(100000, 999999).ToString();

            var existingOtps = await _unitOfWork.Repository<OtpCode>()
                .GetAllAsync(o => o.MobileNumber == dto.Mobile && o.IsActive);

            foreach (var otp in existingOtps)
            {
                otp.IsActive = false;
                _unitOfWork.Repository<OtpCode>().Update(otp);
            }

            var newOtp = new OtpCode
            {
                MobileNumber = dto.Mobile,
                Code = code,
                ExpirationDate = DateTime.UtcNow.AddMinutes(2),
                IsActive = true
            };

            await _unitOfWork.Repository<OtpCode>().AddAsync(newOtp);
            await _unitOfWork.SaveChangesAsync();

            await _smsService.SendOtpSmsAsync(dto.Mobile, code);

            // [اصلاح شده]: لاگینگ ساختاریافته
            _logger.LogInformation(
               "[DEBUG] OTP for {Mobile} is {Code}",
               dto.Mobile,
               code);

            return new AuthResponseDto { IsSuccess = true, Message = "کد تایید با موفقیت ارسال شد." };
        }

        public async Task<AuthResponseDto> VerifyOtpAsync(VerifyOtpDto dto)
        {
            var otpRecord = await _unitOfWork.Repository<OtpCode>()
                .GetAsync(o => o.MobileNumber == dto.Mobile && o.Code == dto.Code && o.IsActive);

            if (otpRecord == null || otpRecord.ExpirationDate < DateTime.UtcNow)
            {
                return new AuthResponseDto { IsSuccess = false, Message = "کد وارد شده نامعتبر یا منقضی شده است." };
            }

            otpRecord.IsActive = false;
            _unitOfWork.Repository<OtpCode>().Update(otpRecord);

            var user = await _userManager.FindByNameAsync(dto.Mobile);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = dto.Mobile,
                    PhoneNumber = dto.Mobile,
                    IsActive = true,
                    PhoneNumberConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);

                if (!createResult.Succeeded)
                {
                    return new AuthResponseDto { IsSuccess = false, Message = "خطا در ثبت‌نام کاربر." };
                }

                // [اصلاح شده]: استفاده از SystemRoles
                await _userManager.AddToRoleAsync(user, SystemRoles.User);
            }

            await _unitOfWork.SaveChangesAsync();

            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = await GenerateJwtAccessToken(user, roles.ToList());
            var refreshToken = GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshToken,
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponseDto
            {
                IsSuccess = true,
                Message = "ورود با موفقیت انجام شد.",
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                UserId = user.Id
            };
        }

        public async Task<AuthResponseDto> RevokeUserTokensAsync(int userId)
        {
            var userTokens = await _unitOfWork.Repository<RefreshToken>()
                .GetAllAsync(r => r.UserId == userId && !r.IsRevoked);

            if (!userTokens.Any())
            {
                return new AuthResponseDto { IsSuccess = true, Message = "توکن فعالی برای ابطال یافت نشد." };
            }

            foreach (var token in userTokens)
            {
                token.IsRevoked = true;
                _unitOfWork.Repository<RefreshToken>().Update(token);
            }

            await _unitOfWork.SaveChangesAsync();
            return new AuthResponseDto { IsSuccess = true, Message = "تمامی نشست‌های فعال کاربر با موفقیت خاتمه یافتند." };
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
        {
            var storedToken = await _unitOfWork.Repository<RefreshToken>()
                .GetAsync(r => r.Token == refreshToken, includeProperties: "User");

            if (storedToken == null || storedToken.IsRevoked || storedToken.ExpiryDate <= DateTime.UtcNow)
            {
                return new AuthResponseDto { IsSuccess = false, Message = "توکن نامعتبر است." };
            }

            storedToken.IsRevoked = true;
            _unitOfWork.Repository<RefreshToken>().Update(storedToken);

            var user = storedToken.User;
            if (user == null)
            {
                return new AuthResponseDto { IsSuccess = false, Message = "کاربر یافت نشد." };
            }

            var roles = await _userManager.GetRolesAsync(user);
            var newAccessToken = await GenerateJwtAccessToken(user, roles.ToList());
            var newRefreshToken = GenerateRefreshToken();

            var newRefreshTokenEntity = new RefreshToken
            {
                Token = newRefreshToken,
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            await _unitOfWork.Repository<RefreshToken>().AddAsync(newRefreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponseDto
            {
                IsSuccess = true,
                Message = "توکن با موفقیت تمدید شد.",
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                UserId = user.Id
            };
        }

        public async Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request)
        {
            var user = await _userManager.FindByNameAsync(request.Mobile);

            // ۱. اگر کاربر وجود دارد اما غیرفعال (مسدود) است
            if (user != null && !user.IsActive)
            {
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("حساب کاربری شما غیرفعال شده است.");
            }

            // ۲. اگر کاربر اصلا وجود ندارد -> ثبت‌نام خودکار
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = request.Mobile,
                    PhoneNumber = request.Mobile,
                    IsActive = true // کاربر جدید به صورت پیش‌فرض فعال است
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    _logger.LogError("Failed to auto-register user {Mobile}. Errors: {Errors}", request.Mobile, string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطا در ایجاد حساب کاربری جدید.");
                }

                _logger.LogInformation("New user automatically registered with mobile {Mobile}", request.Mobile);
            }

            // ۳. بررسی نیاز به کلمه عبور بر اساس نقش (کاربران جدید نقشی ندارند، پس فالس می‌شود)
            var userRoles = await _userManager.GetRolesAsync(user);
            bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

            // ۴. تولید کد OTP
            var code = SecurityHelper.GenerateSecureOtp();
            user.TwoFactorCode = code;
            user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3); // انقضا ۳ دقیقه‌ای

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                _logger.LogError("Failed to update user with OTP code for user {Mobile}", request.Mobile);
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
            }

            // ۵. ارسال پیامک
            await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

            _logger.LogInformation("[DEBUG-MOBILE-FIRST] OTP for {Mobile} is {Code}", request.Mobile, code);

            return ServiceResult<AdminLoginStepOneResponseDto>.Success(new AdminLoginStepOneResponseDto
            {
                UserId = user.Id,
                RequiresPassword = requiresPassword
            });
        }

        //public async Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request)
        //{
        //    var user = await _userManager.FindByNameAsync(request.Mobile);

        //    if (user == null || !user.IsActive)
        //    {
        //        return ServiceResult<AdminLoginStepOneResponseDto>.Failure("حساب کاربری یافت نشد یا غیرفعال است.");
        //    }

        //    // بررسی نیاز به کلمه عبور بر اساس نقش
        //    var userRoles = await _userManager.GetRolesAsync(user);
        //    bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

        //    // تولید کد OTP
        //    var code = SecurityHelper.GenerateSecureOtp();
        //    user.TwoFactorCode = code;
        //    user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3); // انقضا ۳ دقیقه‌ای

        //    var updateResult = await _userManager.UpdateAsync(user);
        //    if (!updateResult.Succeeded)
        //    {
        //        _logger.LogError("Failed to update user with OTP code for user {Mobile}", request.Mobile);
        //        return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
        //    }

        //    // ارسال پیامک
        //    await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

        //    _logger.LogInformation("[DEBUG-MOBILE-FIRST] OTP for {Mobile} is {Code}", request.Mobile, code);

        //    return ServiceResult<AdminLoginStepOneResponseDto>.Success(new AdminLoginStepOneResponseDto
        //    {
        //        UserId = user.Id,
        //        RequiresPassword = requiresPassword
        //    });
        //}

        public async Task<ServiceResult<AuthResponseDto>> CompleteAdminLoginAsync(AdminLoginStepTwoRequestDto request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());

            if (user == null || !user.IsActive)
            {
                return ServiceResult<AuthResponseDto>.Failure("کاربر یافت نشد. لطفا فرآیند ورود را مجددا آغاز کنید.");
            }

            var userRoles = await _userManager.GetRolesAsync(user);
            bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

            // اگر کاربر ادمین است، حتما باید پسورد صحیح وارد کرده باشد
            if (requiresPassword)
            {
                if (string.IsNullOrEmpty(request.Password))
                {
                    return ServiceResult<AuthResponseDto>.Failure("وارد کردن کلمه عبور الزامی است.");
                }

                var checkPasswordResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
                if (checkPasswordResult.IsLockedOut)
                {
                    return ServiceResult<AuthResponseDto>.Failure("حساب کاربری به دلیل تلاش‌های ناموفق مسدود شده است.");
                }
                if (!checkPasswordResult.Succeeded)
                {
                    return ServiceResult<AuthResponseDto>.Failure("کلمه عبور اشتباه است.");
                }
            }

            // بررسی کد OTP
            if (string.IsNullOrEmpty(user.TwoFactorCode) || user.TwoFactorCode != request.Code)
            {
                return ServiceResult<AuthResponseDto>.Failure("کد وارد شده نامعتبر است.");
            }

            // بررسی تاریخ انقضای کد OTP
            if (!user.TwoFactorCodeExpiry.HasValue || user.TwoFactorCodeExpiry.Value < DateTime.UtcNow)
            {
                return ServiceResult<AuthResponseDto>.Failure("کد وارد شده منقضی شده است. لطفا فرآیند ورود را مجددا آغاز کنید.");
            }

            // پاکسازی کد پس از استفاده موفق
            user.TwoFactorCode = null;
            user.TwoFactorCodeExpiry = null;
            await _userManager.UpdateAsync(user);

            // صدور توکن‌ها
            var roles = await _userManager.GetRolesAsync(user);
            var accessToken = await GenerateJwtAccessToken(user, roles.ToList());
            var refreshToken = GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshToken,
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddDays(request.RememberMe ? 30 : 7),
                IsRevoked = false
            };

            await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<AuthResponseDto>.Success(new AuthResponseDto
            {
                IsSuccess = true,
                Message = "ورود با موفقیت انجام شد.",
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                UserId = user.Id
            });
        }

        public async Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            var user = await _userManager.FindByNameAsync(request.UserName)
                       ?? await _userManager.FindByEmailAsync(request.UserName);

            // پیام مبهم برای جلوگیری از حملات User Enumeration
            if (user == null || !user.IsActive)
            {
                return new AuthResponseDto { IsSuccess = true, Message = "در صورت صحت اطلاعات، دستورالعمل بازیابی ارسال خواهد شد." };
            }

            var roles = await _userManager.GetRolesAsync(user);

            // استفاده از SystemRoles
            if (roles.Contains(SystemRoles.Developer))
            {
                return new AuthResponseDto { IsSuccess = false, Message = "توسعه‌دهندگان مجاز به استفاده از این قابلیت نیستند." };
            }

            // [اصلاح شده]: تولید OTP عددی امن به جای توکن طولانی Identity
            var resetCode = SecurityHelper.GenerateSecureOtp();

            // [اضافه شده]: ذخیره کد و تاریخ انقضا برای اعتبارسنجی در مرحله بعد
            // نکته: اگر فیلد مجزایی برای ResetCode ندارید، می‌توانید موقتا از همان TwoFactorCode استفاده کنید
            user.TwoFactorCode = resetCode;
            user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(2); // انقضا پس از ۲ دقیقه

            await _userManager.UpdateAsync(user);

            // ارسال توکن از طریق پیامک
            // await _smsService.SendSmsAsync(user.PhoneNumber, $"کد تایید شما برای بازیابی رمز عبور: {resetCode}");

            // لاگ کردن کد با ساختار استاندارد (فقط در محیط Development/تست)
            _logger.LogInformation("[DEBUG] Password Reset OTP for {UserName} is {ResetCode}", user.UserName, resetCode);

            return new AuthResponseDto { IsSuccess = true, Message = "کد تایید بازیابی رمز عبور با موفقیت ارسال شد." };
        }

        public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            var user = await _userManager.FindByNameAsync(request.UserName)
                       ?? await _userManager.FindByEmailAsync(request.UserName);

            if (user == null || !user.IsActive)
            {
                return new AuthResponseDto { IsSuccess = false, Message = "درخواست نامعتبر است." };
            }

            var roles = await _userManager.GetRolesAsync(user);
            // [اصلاح شده]: استفاده از SystemRoles
            if (roles.Contains(SystemRoles.Developer))
            {
                return new AuthResponseDto { IsSuccess = false, Message = "درخواست نامعتبر است." };
            }

            var result = await _userManager.ResetPasswordAsync(user, request.ResetCode, request.NewPassword);

            if (!result.Succeeded)
            {
                var errors = string.Join(" | ", result.Errors.Select(e => e.Description));
                return new AuthResponseDto { IsSuccess = false, Message = $"خطا در تغییر رمز عبور: {errors}" };
            }

            return new AuthResponseDto { IsSuccess = true, Message = "رمز عبور با موفقیت تغییر یافت." };
        }

        public async Task<ServiceResult<bool>> ResendAdminTwoFactorCodeAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (user == null || !user.IsActive)
            {
                return ServiceResult<bool>.Failure("کاربر یافت نشد یا حساب کاربری غیرفعال است.");
            }

            // --- بخش بررسی Role ها به طور کامل حذف شد ---

            var code = SecurityHelper.GenerateSecureOtp();
            user.TwoFactorCode = code;
            user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3);

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                _logger.LogError("Failed to update user with resend 2FA code for user {UserName}", user.UserName);
                return ServiceResult<bool>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
            }

            await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

            _logger.LogInformation("[DEBUG-2FA-RESEND] OTP for admin {UserName} is {Code}", user.UserName, code);

            return ServiceResult<bool>.Success(true);
        }

        private async Task<string> GenerateJwtAccessToken(ApplicationUser user, List<string> roles)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
                new Claim(ClaimTypes.MobilePhone, user.PhoneNumber ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("FullName", string.IsNullOrWhiteSpace(user.FirstName)
                    ? (user.UserName ?? string.Empty)
                    : $"{user.FirstName} {user.LastName}".Trim())
            };

            foreach (var roleName in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, roleName));
                claims.Add(new Claim("role", roleName));

                var role = await _roleManager.FindByNameAsync(roleName);
                if (role != null)
                {
                    claims.Add(new Claim("DisplayName", role.DisplayName ?? roleName));

                    var roleClaims = await _roleManager.GetClaimsAsync(role);
                    foreach (var claim in roleClaims)
                    {
                        claims.Add(new Claim("Permission", claim.Value));
                    }
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["JwtSettings:Issuer"],
                audience: _configuration["JwtSettings:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

    }
}
