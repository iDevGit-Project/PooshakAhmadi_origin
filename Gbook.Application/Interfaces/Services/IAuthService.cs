using Gbook.Application.DTOs;
using Gbook.Application.DTOs.Auth;
using Gbook.Domain.DTOs;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.Interfaces.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> SendOtpAsync(SendOtpDto dto);
        Task<AuthResponseDto> VerifyOtpAsync(VerifyOtpDto dto);

        // --- متدهای جدید Mobile-First ---
        Task<ServiceResult<AdminLoginStepOneResponseDto>> InitiateAdminLoginAsync(AdminLoginStepOneRequestDto request);
        Task<ServiceResult<AuthResponseDto>> CompleteAdminLoginAsync(AdminLoginStepTwoRequestDto request);
        Task<ServiceResult<bool>> ResendAdminTwoFactorCodeAsync(int userId);

        //Task<ServiceResult<AdminLoginApiResponse>> AdminLoginAsync(AdminLoginRequestDto request);
        //Task<ServiceResult<AuthResponseDto>> VerifyAdminTwoFactorAsync(VerifyAdminTwoFactorDto request);
        //Task<ServiceResult<bool>> ResendAdminTwoFactorCodeAsync(int userId);

        Task<AuthResponseDto> RefreshTokenAsync(string refreshToken);
        Task<AuthResponseDto> RevokeUserTokensAsync(int userId);

        Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request);
        Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request);
    }
    public class ServiceResult<T>
    {
        public bool IsSuccess { get; private set; }
        public T Data { get; private set; }
        public string ErrorMessage { get; private set; }

        public static ServiceResult<T> Success(T data) => new ServiceResult<T> { IsSuccess = true, Data = data };
        public static ServiceResult<T> Failure(string errorMessage) => new ServiceResult<T> { IsSuccess = false, ErrorMessage = errorMessage };
    }

}
