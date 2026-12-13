using Gbook.Application.DTOs;
using Gbook.Application.DTOs.Auth;
using Gbook.Application.Helpers;
using Gbook.Domain.Common;
using Gbook.Domain.DTOs;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
using System.Threading.RateLimiting;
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
        private readonly Gbook.Domain.Context.ApplicationDbContext _db;
        private static readonly PartitionedRateLimiter<string> OtpAttempts =
            PartitionedRateLimiter.Create<string, string>(key =>
                RateLimitPartition.GetFixedWindowLimiter(key, k => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = k.StartsWith("send:", StringComparison.Ordinal) ? 1 : 5,
                    Window = k.StartsWith("send:", StringComparison.Ordinal) ? TimeSpan.FromMinutes(1) : TimeSpan.FromMinutes(3),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

        private static bool AllowOtpAttempt(string key)
        {
            using var lease = OtpAttempts.AttemptAcquire(key);
            return lease.IsAcquired;
        }

        public AuthService(
            IUnitOfWork uow,
            IConfiguration configuration,
            ISmsService smsService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            ILogger<AuthService> logger,
            Gbook.Domain.Context.ApplicationDbContext db)
        {
            _unitOfWork = uow;
            _configuration = configuration;
            _userManager = userManager;
            _smsService = smsService;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
            _db = db;
        }

        public async Task<AuthResponseDto> SendOtpAsync(SendOtpDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Mobile) || dto.Mobile.Length > 64) return AuthFailure("شماره موبایل نامعتبر است.");
            if (!AllowOtpAttempt("send:" + dto.Mobile.Trim())) return AuthFailure("لطفاً یک دقیقه بعد دوباره تلاش کنید.");
            var user = await _userManager.FindByNameAsync(dto.Mobile);
            if (user != null && (!user.IsActive || IsAdministrative(await _userManager.GetRolesAsync(user))))
                return AuthFailure("ورود از این مسیر برای این حساب مجاز نیست.");

            // Use a cryptographically secure generator; OTP is never logged.
            var code = NewOtp();
            await using (var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
            {
                var existing = await _db.OtpCodes.Where(o => o.MobileNumber == dto.Mobile && o.IsActive).ToListAsync();
                foreach (var otp in existing) otp.IsActive = false;
                _db.OtpCodes.Add(new OtpCode
                {
                    MobileNumber = dto.Mobile,
                    Code = code,
                    ExpirationDate = DateTime.UtcNow.AddMinutes(2),
                    IsActive = true
                });
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            if (!await _smsService.SendOtpSmsAsync(dto.Mobile, code))
            {
                var failed = await _db.OtpCodes.Where(o => o.MobileNumber == dto.Mobile && o.Code == code && o.IsActive).ToListAsync();
                foreach (var otp in failed) otp.IsActive = false;
                await _db.SaveChangesAsync();
                return AuthFailure("ارسال کد تأیید انجام نشد.");
            }
            return new AuthResponseDto { IsSuccess = true, Message = "کد تایید با موفقیت ارسال شد." };
        }

        public async Task<AuthResponseDto> VerifyOtpAsync(VerifyOtpDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Mobile) || dto.Mobile.Length > 64 || string.IsNullOrWhiteSpace(dto.Code))
                return AuthFailure("درخواست نامعتبر است.");
            if (!AllowOtpAttempt("verify:" + dto.Mobile.Trim())) return AuthFailure("تعداد تلاش‌ها بیش از حد مجاز است؛ چند دقیقه بعد تلاش کنید.");
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var now = DateTime.UtcNow;
                var otp = await _db.OtpCodes.Where(o => o.MobileNumber == dto.Mobile && o.Code == dto.Code && o.IsActive && o.IsUsed != true && o.ExpirationDate > now)
                    .OrderByDescending(o => o.Id).FirstOrDefaultAsync();
                if (otp == null) return AuthFailure("کد وارد شده نامعتبر یا منقضی شده است.");
                var user = await _userManager.FindByNameAsync(dto.Mobile);
                if (user != null && (!user.IsActive || IsAdministrative(await _userManager.GetRolesAsync(user))))
                    return AuthFailure("ورود از این مسیر برای این حساب مجاز نیست.");

                // Consume before token issuance; RowVersion and transaction prevent concurrent success.
                otp.IsActive = false;
                otp.IsUsed = true;
                await _db.SaveChangesAsync();
                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = dto.Mobile,
                        PhoneNumber = dto.Mobile,
                        IsActive = true,
                        PhoneNumberConfirmed = true
                    };
                    if (!(await _userManager.CreateAsync(user)).Succeeded ||
                        !(await _userManager.AddToRoleAsync(user, SystemRoles.User)).Succeeded)
                        return AuthFailure("خطا در ثبت‌نام کاربر.");
                }
                var response = await IssueTokensAsync(user, 7, "ورود با موفقیت انجام شد.");
                await transaction.CommitAsync();
                return response;
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return AuthFailure("درخواست ورود تکمیل نشد؛ مجدداً تلاش کنید.");
            }
        }

        public async Task<AuthResponseDto> RevokeUserTokensAsync(int userId)
        {
            if (userId <= 0) return AuthFailure("شناسه کاربر نامعتبر است.");
            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var tokens = await _db.RefreshTokens.Where(r => r.UserId == userId && !r.IsRevoked).ToListAsync();
            foreach (var token in tokens) token.IsRevoked = true;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            // Do not widen this existing API's authority to revoking cookies or changing account fields.
            return new AuthResponseDto { IsSuccess = true, Message = "توکن‌های تمدید کاربر ابطال شدند." };
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > 256) return AuthFailure("توکن نامعتبر است.");
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var token = await _db.RefreshTokens.Include(r => r.User).SingleOrDefaultAsync(r => r.Token == refreshToken);
                if (token == null || token.IsRevoked || token.IsDeleted || !token.IsActive || token.ExpiryDate <= DateTime.UtcNow || token.User == null || !token.User.IsActive)
                    return AuthFailure("توکن نامعتبر است.");
                // No legacy refresh token can elevate into a privileged JWT after an account role change.
                // Administrative access uses password re-authentication, not bearer refresh from an unverified origin.
                if (IsAdministrative(await _userManager.GetRolesAsync(token.User)))
                    return AuthFailure("برای تمدید نشست مدیریتی مجدداً وارد شوید.");
                token.IsRevoked = true;
                await _db.SaveChangesAsync();
                var response = await IssueTokensAsync(token.User, 7, "توکن با موفقیت تمدید شد.");
                await transaction.CommitAsync();
                return response;
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return AuthFailure("توکن نامعتبر است یا قبلاً استفاده شده است.");
            }
        }

        public async Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Mobile) || request.Mobile.Length > 64)
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("شماره موبایل نامعتبر است.");
            if (!AllowOtpAttempt("send:" + request.Mobile.Trim()))
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("لطفاً یک دقیقه بعد دوباره تلاش کنید.");
            var user = await _userManager.FindByNameAsync(request.Mobile);
            if (user != null && !user.IsActive)
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("درخواست ورود نامعتبر است.");
            if (user == null)
            {
                user = new ApplicationUser { UserName = request.Mobile, PhoneNumber = request.Mobile, IsActive = true };
                var result = await _userManager.CreateAsync(user);
                if (!result.Succeeded) return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطا در ایجاد حساب کاربری جدید.");
            }
            var requiresPassword = IsAdministrative(await _userManager.GetRolesAsync(user));
            if (string.IsNullOrWhiteSpace(user.PhoneNumber))
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("شماره موبایل معتبر برای حساب ثبت نشده است.");
            var code = NewOtp();
            user.TwoFactorCode = code;
            user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3);
            if (!(await _userManager.UpdateAsync(user)).Succeeded)
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("ذخیره کد تأیید انجام نشد.");
            if (!await _smsService.SendOtpSmsAsync(user.PhoneNumber, code))
            {
                user.TwoFactorCode = null;
                user.TwoFactorCodeExpiry = null;
                await _userManager.UpdateAsync(user);
                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("ارسال کد تأیید انجام نشد.");
            }
            return ServiceResult<AdminLoginStepOneResponseDto>.Success(new AdminLoginStepOneResponseDto { UserId = user.Id, RequiresPassword = requiresPassword });
        }

        public async Task<ServiceResult<AuthResponseDto>> CompleteAdminLoginAsync(AdminLoginStepTwoRequestDto request)
        {
            if (request == null || request.UserId <= 0 || string.IsNullOrWhiteSpace(request.Code))
                return ServiceResult<AuthResponseDto>.Failure("درخواست ورود نامعتبر است.");
            if (!AllowOtpAttempt("verify-user:" + request.UserId))
                return ServiceResult<AuthResponseDto>.Failure("تعداد تلاش‌ها بیش از حد مجاز است؛ چند دقیقه بعد تلاش کنید.");
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var user = await _userManager.FindByIdAsync(request.UserId.ToString());
                if (user == null || !user.IsActive)
                    return ServiceResult<AuthResponseDto>.Failure("درخواست ورود نامعتبر است.");
                var roles = await _userManager.GetRolesAsync(user);
                if (IsAdministrative(roles))
                {
                    if (string.IsNullOrWhiteSpace(request.Password))
                        return ServiceResult<AuthResponseDto>.Failure("وارد کردن کلمه عبور الزامی است.");
                    var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
                    if (!result.Succeeded)
                    {
                        // Persist Identity's lockout counter even though login failed.
                        await transaction.CommitAsync();
                        return ServiceResult<AuthResponseDto>.Failure(result.IsLockedOut ? "حساب موقتاً مسدود شده است." : "کلمه عبور اشتباه است.");
                    }
                }
                if (string.IsNullOrEmpty(user.TwoFactorCode) || user.TwoFactorCode != request.Code ||
                    !user.TwoFactorCodeExpiry.HasValue || user.TwoFactorCodeExpiry.Value <= DateTime.UtcNow)
                    return ServiceResult<AuthResponseDto>.Failure("کد وارد شده نامعتبر یا منقضی شده است.");
                user.TwoFactorCode = null;
                user.TwoFactorCodeExpiry = null;
                if (!(await _userManager.UpdateAsync(user)).Succeeded)
                    return ServiceResult<AuthResponseDto>.Failure("مصرف کد تأیید انجام نشد؛ ورود را مجدداً آغاز کنید.");
                var response = await IssueTokensAsync(user, request.RememberMe ? 30 : 7, "ورود با موفقیت انجام شد.");
                await transaction.CommitAsync();
                return ServiceResult<AuthResponseDto>.Success(response);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return ServiceResult<AuthResponseDto>.Failure("درخواست ورود تکمیل نشد؛ مجدداً تلاش کنید.");
            }
        }

        public Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            // The previous public recovery path did not send an SMS and shared login OTP storage.
            // Fail closed until purpose-bound delivery and verification are implemented.
            return Task.FromResult(AuthFailure("بازیابی عمومی رمز عبور در این نسخه فعال نیست. با مدیر سامانه تماس بگیرید."));
        }

        public Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            return Task.FromResult(AuthFailure("بازیابی عمومی رمز عبور در این نسخه فعال نیست."));
        }

        public async Task<ServiceResult<bool>> ResendAdminTwoFactorCodeAsync(int userId)
        {
            if (userId <= 0) return ServiceResult<bool>.Failure("درخواست نامعتبر است.");
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || !user.IsActive || string.IsNullOrWhiteSpace(user.PhoneNumber))
                return ServiceResult<bool>.Failure("درخواست نامعتبر است.");
            // A resend requires a previous challenge; no code is ever logged.
            if (string.IsNullOrWhiteSpace(user.TwoFactorCode) || !user.TwoFactorCodeExpiry.HasValue)
                return ServiceResult<bool>.Failure("ابتدا فرآیند ورود را آغاز کنید.");
            if (!AllowOtpAttempt("send:" + (user.UserName ?? user.PhoneNumber).Trim()))
                return ServiceResult<bool>.Failure("لطفاً یک دقیقه بعد دوباره تلاش کنید.");
            var code = NewOtp();
            user.TwoFactorCode = code;
            user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3);
            if (!(await _userManager.UpdateAsync(user)).Succeeded)
                return ServiceResult<bool>.Failure("ذخیره کد تأیید انجام نشد.");
            if (!await _smsService.SendOtpSmsAsync(user.PhoneNumber, code))
            {
                user.TwoFactorCode = null;
                user.TwoFactorCodeExpiry = null;
                await _userManager.UpdateAsync(user);
                return ServiceResult<bool>.Failure("ارسال کد تأیید انجام نشد.");
            }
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

            var stamp = await _userManager.GetSecurityStampAsync(user);
            claims.Add(new Claim("session_version", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(stamp)))));

            var addedPermissions = new HashSet<string>(StringComparer.Ordinal);

            foreach (var roleName in roles)
            {
                var role = await _roleManager.FindByNameAsync(roleName);
                if (role != null)
                {
                    var roleClaims = await _roleManager.GetClaimsAsync(role);
                    if (ApplicationRole.IsSuspended(roleName, roleClaims)) continue;
                    claims.Add(new Claim(ClaimTypes.Role, roleName));
                    claims.Add(new Claim("role", roleName));
                    claims.Add(new Claim("DisplayName", role.DisplayName ?? roleName));
                    foreach (var claim in roleClaims)
                    {
                        if (string.Equals(claim.Type, "Permission", StringComparison.Ordinal) &&
                            !string.IsNullOrWhiteSpace(claim.Value) &&
                            addedPermissions.Add(claim.Value))
                        {
                            claims.Add(new Claim("Permission", claim.Value));
                        }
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

        private static bool IsAdministrative(IEnumerable<string> roles) => roles.Any(r =>
            string.Equals(r, SystemRoles.Developer, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r, SystemRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase));

        private static string NewOtp() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static AuthResponseDto AuthFailure(string message) => new AuthResponseDto { IsSuccess = false, Message = message };

        private async Task<AuthResponseDto> IssueTokensAsync(ApplicationUser user, int days, string message)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var access = await GenerateJwtAccessToken(user, roles.ToList());
            var refresh = GenerateRefreshToken();
            _db.RefreshTokens.Add(new RefreshToken
            {
                Token = refresh,
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddDays(days),
                IsRevoked = false,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            return new AuthResponseDto { IsSuccess = true, Message = message, AccessToken = access, RefreshToken = refresh, UserId = user.Id };
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

    }

    //public class AuthService : IAuthService
    //{
    //    private readonly IUnitOfWork _unitOfWork;
    //    private readonly ISmsService _smsService;
    //    private readonly IConfiguration _configuration;
    //    private readonly UserManager<ApplicationUser> _userManager;
    //    private readonly SignInManager<ApplicationUser> _signInManager;
    //    private readonly RoleManager<ApplicationRole> _roleManager;
    //    private readonly ILogger<AuthService> _logger;

    //    public AuthService(
    //        IUnitOfWork uow,
    //        IConfiguration configuration,
    //        ISmsService smsService,
    //        UserManager<ApplicationUser> userManager,
    //        SignInManager<ApplicationUser> signInManager,
    //        RoleManager<ApplicationRole> roleManager,
    //        ILogger<AuthService> logger)
    //    {
    //        _unitOfWork = uow;
    //        _configuration = configuration;
    //        _userManager = userManager;
    //        _smsService = smsService;
    //        _signInManager = signInManager;
    //        _roleManager = roleManager;
    //        _logger = logger;
    //    }

    //    public async Task<AuthResponseDto> SendOtpAsync(SendOtpDto dto)
    //    {
    //        var user = await _userManager.FindByNameAsync(dto.Mobile);

    //        if (user != null)
    //        {
    //            if (!user.IsActive)
    //            {
    //                return new AuthResponseDto { IsSuccess = false, Message = "حساب کاربری شما غیرفعال شده است." };
    //            }

    //            var userRoles = await _userManager.GetRolesAsync(user);
    //            // [اصلاح شده]: استفاده از SystemRoles
    //            if (userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer))
    //            {
    //                return new AuthResponseDto { IsSuccess = false, Message = "ورود مدیران از طریق رمز یکبار مصرف مجاز نیست. لطفاً از طریق پنل مدیریت و با کلمه عبور وارد شوید." };
    //            }
    //        }

    //        var random = new Random();
    //        var code = random.Next(100000, 999999).ToString();

    //        var existingOtps = await _unitOfWork.Repository<OtpCode>()
    //            .GetAllAsync(o => o.MobileNumber == dto.Mobile && o.IsActive);

    //        foreach (var otp in existingOtps)
    //        {
    //            otp.IsActive = false;
    //            _unitOfWork.Repository<OtpCode>().Update(otp);
    //        }

    //        var newOtp = new OtpCode
    //        {
    //            MobileNumber = dto.Mobile,
    //            Code = code,
    //            ExpirationDate = DateTime.UtcNow.AddMinutes(2),
    //            IsActive = true
    //        };

    //        await _unitOfWork.Repository<OtpCode>().AddAsync(newOtp);
    //        await _unitOfWork.SaveChangesAsync();

    //        await _smsService.SendOtpSmsAsync(dto.Mobile, code);

    //        // [اصلاح شده]: لاگینگ ساختاریافته
    //        _logger.LogInformation(
    //           "[DEBUG] OTP for {Mobile} is {Code}",
    //           dto.Mobile,
    //           code);

    //        return new AuthResponseDto { IsSuccess = true, Message = "کد تایید با موفقیت ارسال شد." };
    //    }

    //    public async Task<AuthResponseDto> VerifyOtpAsync(VerifyOtpDto dto)
    //    {
    //        var otpRecord = await _unitOfWork.Repository<OtpCode>()
    //            .GetAsync(o => o.MobileNumber == dto.Mobile && o.Code == dto.Code && o.IsActive);

    //        if (otpRecord == null || otpRecord.ExpirationDate < DateTime.UtcNow)
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "کد وارد شده نامعتبر یا منقضی شده است." };
    //        }

    //        otpRecord.IsActive = false;
    //        _unitOfWork.Repository<OtpCode>().Update(otpRecord);

    //        var user = await _userManager.FindByNameAsync(dto.Mobile);

    //        if (user == null)
    //        {
    //            user = new ApplicationUser
    //            {
    //                UserName = dto.Mobile,
    //                PhoneNumber = dto.Mobile,
    //                IsActive = true,
    //                PhoneNumberConfirmed = true
    //            };

    //            var createResult = await _userManager.CreateAsync(user);

    //            if (!createResult.Succeeded)
    //            {
    //                return new AuthResponseDto { IsSuccess = false, Message = "خطا در ثبت‌نام کاربر." };
    //            }

    //            // [اصلاح شده]: استفاده از SystemRoles
    //            await _userManager.AddToRoleAsync(user, SystemRoles.User);
    //        }

    //        await _unitOfWork.SaveChangesAsync();

    //        var roles = await _userManager.GetRolesAsync(user);
    //        var accessToken = await GenerateJwtAccessToken(user, roles.ToList());
    //        var refreshToken = GenerateRefreshToken();

    //        var refreshTokenEntity = new RefreshToken
    //        {
    //            Token = refreshToken,
    //            UserId = user.Id,
    //            ExpiryDate = DateTime.UtcNow.AddDays(7),
    //            IsRevoked = false
    //        };

    //        await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshTokenEntity);
    //        await _unitOfWork.SaveChangesAsync();

    //        return new AuthResponseDto
    //        {
    //            IsSuccess = true,
    //            Message = "ورود با موفقیت انجام شد.",
    //            AccessToken = accessToken,
    //            RefreshToken = refreshToken,
    //            UserId = user.Id
    //        };
    //    }

    //    public async Task<AuthResponseDto> RevokeUserTokensAsync(int userId)
    //    {
    //        var userTokens = await _unitOfWork.Repository<RefreshToken>()
    //            .GetAllAsync(r => r.UserId == userId && !r.IsRevoked);

    //        if (!userTokens.Any())
    //        {
    //            return new AuthResponseDto { IsSuccess = true, Message = "توکن فعالی برای ابطال یافت نشد." };
    //        }

    //        foreach (var token in userTokens)
    //        {
    //            token.IsRevoked = true;
    //            _unitOfWork.Repository<RefreshToken>().Update(token);
    //        }

    //        await _unitOfWork.SaveChangesAsync();
    //        return new AuthResponseDto { IsSuccess = true, Message = "تمامی نشست‌های فعال کاربر با موفقیت خاتمه یافتند." };
    //    }

    //    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    //    {
    //        var storedToken = await _unitOfWork.Repository<RefreshToken>()
    //            .GetAsync(r => r.Token == refreshToken, includeProperties: "User");

    //        if (storedToken == null || storedToken.IsRevoked || storedToken.ExpiryDate <= DateTime.UtcNow)
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "توکن نامعتبر است." };
    //        }

    //        storedToken.IsRevoked = true;
    //        _unitOfWork.Repository<RefreshToken>().Update(storedToken);

    //        var user = storedToken.User;
    //        if (user == null)
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "کاربر یافت نشد." };
    //        }

    //        var roles = await _userManager.GetRolesAsync(user);
    //        var newAccessToken = await GenerateJwtAccessToken(user, roles.ToList());
    //        var newRefreshToken = GenerateRefreshToken();

    //        var newRefreshTokenEntity = new RefreshToken
    //        {
    //            Token = newRefreshToken,
    //            UserId = user.Id,
    //            ExpiryDate = DateTime.UtcNow.AddDays(7),
    //            IsRevoked = false
    //        };

    //        await _unitOfWork.Repository<RefreshToken>().AddAsync(newRefreshTokenEntity);
    //        await _unitOfWork.SaveChangesAsync();

    //        return new AuthResponseDto
    //        {
    //            IsSuccess = true,
    //            Message = "توکن با موفقیت تمدید شد.",
    //            AccessToken = newAccessToken,
    //            RefreshToken = newRefreshToken,
    //            UserId = user.Id
    //        };
    //    }

    //    public async Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request)
    //    {
    //        var user = await _userManager.FindByNameAsync(request.Mobile);

    //        // ۱. اگر کاربر وجود دارد اما غیرفعال (مسدود) است
    //        if (user != null && !user.IsActive)
    //        {
    //            return ServiceResult<AdminLoginStepOneResponseDto>.Failure("حساب کاربری شما غیرفعال شده است.");
    //        }

    //        // ۲. اگر کاربر اصلا وجود ندارد -> ثبت‌نام خودکار
    //        if (user == null)
    //        {
    //            user = new ApplicationUser
    //            {
    //                UserName = request.Mobile,
    //                PhoneNumber = request.Mobile,
    //                IsActive = true // کاربر جدید به صورت پیش‌فرض فعال است
    //            };

    //            var createResult = await _userManager.CreateAsync(user);
    //            if (!createResult.Succeeded)
    //            {
    //                _logger.LogError("Failed to auto-register user {Mobile}. Errors: {Errors}", request.Mobile, string.Join(", ", createResult.Errors.Select(e => e.Description)));
    //                return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطا در ایجاد حساب کاربری جدید.");
    //            }

    //            _logger.LogInformation("New user automatically registered with mobile {Mobile}", request.Mobile);
    //        }

    //        // ۳. بررسی نیاز به کلمه عبور بر اساس نقش (کاربران جدید نقشی ندارند، پس فالس می‌شود)
    //        var userRoles = await _userManager.GetRolesAsync(user);
    //        bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

    //        // ۴. تولید کد OTP
    //        var code = SecurityHelper.GenerateSecureOtp();
    //        user.TwoFactorCode = code;
    //        user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3); // انقضا ۳ دقیقه‌ای

    //        var updateResult = await _userManager.UpdateAsync(user);
    //        if (!updateResult.Succeeded)
    //        {
    //            _logger.LogError("Failed to update user with OTP code for user {Mobile}", request.Mobile);
    //            return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
    //        }

    //        // ۵. ارسال پیامک
    //        await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

    //        _logger.LogInformation("[DEBUG-MOBILE-FIRST] OTP for {Mobile} is {Code}", request.Mobile, code);

    //        return ServiceResult<AdminLoginStepOneResponseDto>.Success(new AdminLoginStepOneResponseDto
    //        {
    //            UserId = user.Id,
    //            RequiresPassword = requiresPassword
    //        });
    //    }

    //    //public async Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request)
    //    //{
    //    //    var user = await _userManager.FindByNameAsync(request.Mobile);

    //    //    if (user == null || !user.IsActive)
    //    //    {
    //    //        return ServiceResult<AdminLoginStepOneResponseDto>.Failure("حساب کاربری یافت نشد یا غیرفعال است.");
    //    //    }

    //    //    // بررسی نیاز به کلمه عبور بر اساس نقش
    //    //    var userRoles = await _userManager.GetRolesAsync(user);
    //    //    bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

    //    //    // تولید کد OTP
    //    //    var code = SecurityHelper.GenerateSecureOtp();
    //    //    user.TwoFactorCode = code;
    //    //    user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3); // انقضا ۳ دقیقه‌ای

    //    //    var updateResult = await _userManager.UpdateAsync(user);
    //    //    if (!updateResult.Succeeded)
    //    //    {
    //    //        _logger.LogError("Failed to update user with OTP code for user {Mobile}", request.Mobile);
    //    //        return ServiceResult<AdminLoginStepOneResponseDto>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
    //    //    }

    //    //    // ارسال پیامک
    //    //    await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

    //    //    _logger.LogInformation("[DEBUG-MOBILE-FIRST] OTP for {Mobile} is {Code}", request.Mobile, code);

    //    //    return ServiceResult<AdminLoginStepOneResponseDto>.Success(new AdminLoginStepOneResponseDto
    //    //    {
    //    //        UserId = user.Id,
    //    //        RequiresPassword = requiresPassword
    //    //    });
    //    //}

    //    public async Task<ServiceResult<AuthResponseDto>> CompleteAdminLoginAsync(AdminLoginStepTwoRequestDto request)
    //    {
    //        var user = await _userManager.FindByIdAsync(request.UserId.ToString());

    //        if (user == null || !user.IsActive)
    //        {
    //            return ServiceResult<AuthResponseDto>.Failure("کاربر یافت نشد. لطفا فرآیند ورود را مجددا آغاز کنید.");
    //        }

    //        var userRoles = await _userManager.GetRolesAsync(user);
    //        bool requiresPassword = userRoles.Contains(SystemRoles.Admin) || userRoles.Contains(SystemRoles.Developer);

    //        // اگر کاربر ادمین است، حتما باید پسورد صحیح وارد کرده باشد
    //        if (requiresPassword)
    //        {
    //            if (string.IsNullOrEmpty(request.Password))
    //            {
    //                return ServiceResult<AuthResponseDto>.Failure("وارد کردن کلمه عبور الزامی است.");
    //            }

    //            var checkPasswordResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
    //            if (checkPasswordResult.IsLockedOut)
    //            {
    //                return ServiceResult<AuthResponseDto>.Failure("حساب کاربری به دلیل تلاش‌های ناموفق مسدود شده است.");
    //            }
    //            if (!checkPasswordResult.Succeeded)
    //            {
    //                return ServiceResult<AuthResponseDto>.Failure("کلمه عبور اشتباه است.");
    //            }
    //        }

    //        // بررسی کد OTP
    //        if (string.IsNullOrEmpty(user.TwoFactorCode) || user.TwoFactorCode != request.Code)
    //        {
    //            return ServiceResult<AuthResponseDto>.Failure("کد وارد شده نامعتبر است.");
    //        }

    //        // بررسی تاریخ انقضای کد OTP
    //        if (!user.TwoFactorCodeExpiry.HasValue || user.TwoFactorCodeExpiry.Value < DateTime.UtcNow)
    //        {
    //            return ServiceResult<AuthResponseDto>.Failure("کد وارد شده منقضی شده است. لطفا فرآیند ورود را مجددا آغاز کنید.");
    //        }

    //        // پاکسازی کد پس از استفاده موفق
    //        user.TwoFactorCode = null;
    //        user.TwoFactorCodeExpiry = null;
    //        await _userManager.UpdateAsync(user);

    //        // صدور توکن‌ها
    //        var roles = await _userManager.GetRolesAsync(user);
    //        var accessToken = await GenerateJwtAccessToken(user, roles.ToList());
    //        var refreshToken = GenerateRefreshToken();

    //        var refreshTokenEntity = new RefreshToken
    //        {
    //            Token = refreshToken,
    //            UserId = user.Id,
    //            ExpiryDate = DateTime.UtcNow.AddDays(request.RememberMe ? 30 : 7),
    //            IsRevoked = false
    //        };

    //        await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshTokenEntity);
    //        await _unitOfWork.SaveChangesAsync();

    //        return ServiceResult<AuthResponseDto>.Success(new AuthResponseDto
    //        {
    //            IsSuccess = true,
    //            Message = "ورود با موفقیت انجام شد.",
    //            AccessToken = accessToken,
    //            RefreshToken = refreshToken,
    //            UserId = user.Id
    //        });
    //    }

    //    public async Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
    //    {
    //        var user = await _userManager.FindByNameAsync(request.UserName)
    //                   ?? await _userManager.FindByEmailAsync(request.UserName);

    //        // پیام مبهم برای جلوگیری از حملات User Enumeration
    //        if (user == null || !user.IsActive)
    //        {
    //            return new AuthResponseDto { IsSuccess = true, Message = "در صورت صحت اطلاعات، دستورالعمل بازیابی ارسال خواهد شد." };
    //        }

    //        var roles = await _userManager.GetRolesAsync(user);

    //        // استفاده از SystemRoles
    //        if (roles.Contains(SystemRoles.Developer))
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "توسعه‌دهندگان مجاز به استفاده از این قابلیت نیستند." };
    //        }

    //        // [اصلاح شده]: تولید OTP عددی امن به جای توکن طولانی Identity
    //        var resetCode = SecurityHelper.GenerateSecureOtp();

    //        // [اضافه شده]: ذخیره کد و تاریخ انقضا برای اعتبارسنجی در مرحله بعد
    //        // نکته: اگر فیلد مجزایی برای ResetCode ندارید، می‌توانید موقتا از همان TwoFactorCode استفاده کنید
    //        user.TwoFactorCode = resetCode;
    //        user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(2); // انقضا پس از ۲ دقیقه

    //        await _userManager.UpdateAsync(user);

    //        // ارسال توکن از طریق پیامک
    //        // await _smsService.SendSmsAsync(user.PhoneNumber, $"کد تایید شما برای بازیابی رمز عبور: {resetCode}");

    //        // لاگ کردن کد با ساختار استاندارد (فقط در محیط Development/تست)
    //        _logger.LogInformation("[DEBUG] Password Reset OTP for {UserName} is {ResetCode}", user.UserName, resetCode);

    //        return new AuthResponseDto { IsSuccess = true, Message = "کد تایید بازیابی رمز عبور با موفقیت ارسال شد." };
    //    }

    //    public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
    //    {
    //        var user = await _userManager.FindByNameAsync(request.UserName)
    //                   ?? await _userManager.FindByEmailAsync(request.UserName);

    //        if (user == null || !user.IsActive)
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "درخواست نامعتبر است." };
    //        }

    //        var roles = await _userManager.GetRolesAsync(user);
    //        // [اصلاح شده]: استفاده از SystemRoles
    //        if (roles.Contains(SystemRoles.Developer))
    //        {
    //            return new AuthResponseDto { IsSuccess = false, Message = "درخواست نامعتبر است." };
    //        }

    //        var result = await _userManager.ResetPasswordAsync(user, request.ResetCode, request.NewPassword);

    //        if (!result.Succeeded)
    //        {
    //            var errors = string.Join(" | ", result.Errors.Select(e => e.Description));
    //            return new AuthResponseDto { IsSuccess = false, Message = $"خطا در تغییر رمز عبور: {errors}" };
    //        }

    //        return new AuthResponseDto { IsSuccess = true, Message = "رمز عبور با موفقیت تغییر یافت." };
    //    }

    //    public async Task<ServiceResult<bool>> ResendAdminTwoFactorCodeAsync(int userId)
    //    {
    //        var user = await _userManager.FindByIdAsync(userId.ToString());

    //        if (user == null || !user.IsActive)
    //        {
    //            return ServiceResult<bool>.Failure("کاربر یافت نشد یا حساب کاربری غیرفعال است.");
    //        }

    //        // --- بخش بررسی Role ها به طور کامل حذف شد ---

    //        var code = SecurityHelper.GenerateSecureOtp();
    //        user.TwoFactorCode = code;
    //        user.TwoFactorCodeExpiry = DateTime.UtcNow.AddMinutes(3);

    //        var updateResult = await _userManager.UpdateAsync(user);
    //        if (!updateResult.Succeeded)
    //        {
    //            _logger.LogError("Failed to update user with resend 2FA code for user {UserName}", user.UserName);
    //            return ServiceResult<bool>.Failure("خطایی در سرور رخ داد، لطفا مجددا تلاش کنید.");
    //        }

    //        await _smsService.SendOtpSmsAsync(user.PhoneNumber, code);

    //        _logger.LogInformation("[DEBUG-2FA-RESEND] OTP for admin {UserName} is {Code}", user.UserName, code);

    //        return ServiceResult<bool>.Success(true);
    //    }

    //    private async Task<string> GenerateJwtAccessToken(ApplicationUser user, List<string> roles)
    //    {
    //        var claims = new List<Claim>
    //        {
    //            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
    //            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
    //            new Claim(ClaimTypes.MobilePhone, user.PhoneNumber ?? string.Empty),
    //            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
    //            new Claim("FullName", string.IsNullOrWhiteSpace(user.FirstName)
    //                ? (user.UserName ?? string.Empty)
    //                : $"{user.FirstName} {user.LastName}".Trim())
    //        };

    //        foreach (var roleName in roles)
    //        {
    //            claims.Add(new Claim(ClaimTypes.Role, roleName));
    //            claims.Add(new Claim("role", roleName));

    //            var role = await _roleManager.FindByNameAsync(roleName);
    //            if (role != null)
    //            {
    //                claims.Add(new Claim("DisplayName", role.DisplayName ?? roleName));

    //                var roleClaims = await _roleManager.GetClaimsAsync(role);
    //                foreach (var claim in roleClaims)
    //                {
    //                    claims.Add(new Claim("Permission", claim.Value));
    //                }
    //            }
    //        }

    //        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]));
    //        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    //        var token = new JwtSecurityToken(
    //            issuer: _configuration["JwtSettings:Issuer"],
    //            audience: _configuration["JwtSettings:Audience"],
    //            claims: claims,
    //            expires: DateTime.UtcNow.AddMinutes(15),
    //            signingCredentials: creds
    //        );

    //        return new JwtSecurityTokenHandler().WriteToken(token);
    //    }

    //    private string GenerateRefreshToken()
    //    {
    //        var randomNumber = new byte[32];
    //        using var rng = RandomNumberGenerator.Create();
    //        rng.GetBytes(randomNumber);
    //        return Convert.ToBase64String(randomNumber);
    //    }

    //}
}
