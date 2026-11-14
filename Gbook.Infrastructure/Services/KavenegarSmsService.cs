using Gbook.Application.Interfaces.Services;
using Kavenegar;
using Kavenegar.Core.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Services
{
    public class KavenegarSmsService : ISmsService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<KavenegarSmsService> _logger;

        public KavenegarSmsService(HttpClient httpClient, IConfiguration configuration, ILogger<KavenegarSmsService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendOtpSmsAsync(string phoneNumber, string Code)
        {
            try
            {
                var apiKey = _configuration["Kavenegar:ApiKey"];
                var template = _configuration["Kavenegar:OtpTemplate"];

                // ساخت آدرس درخواست بر اساس مستندات کاوه‌نگار
                // پارامتر token در کاوه‌نگار همان کد تایید است
                var url = $"https://api.kavenegar.com/v1/{apiKey}/verify/lookup.json?receptor={phoneNumber}&token={Code}&template={template}";

                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                // ثبت خطا در صورت عدم موفقیت در ارسال
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning($"Kavenegar SMS Error: {response.StatusCode} - {errorContent}");

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while sending SMS via Kavenegar.");
                return false;
            }
        }
    }
}
