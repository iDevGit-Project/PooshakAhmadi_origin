using Gbook.Domain.Common;
using System.Net;
using System.Text.Json;

namespace Gbook.Web.Middlewares
{
    public class ErrorHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlerMiddleware> _logger;

        public ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                // عبور درخواست به لایه‌های بعدی
                await _next(context);
            }
            catch (Exception error)
            {
                // در صورت بروز خطا، این بخش اجرا می‌شود
                var response = context.Response;
                response.ContentType = "application/json";

                var responseModel = Result<string>.Failure(error.Message);

                // تعیین وضعیت کد HTTP بر اساس نوع خطا
                switch (error)
                {
                    case UnauthorizedAccessException e:
                        // خطای عدم دسترسی
                        response.StatusCode = (int)HttpStatusCode.Unauthorized;
                        responseModel.Message = "شما به این بخش دسترسی ندارید.";
                        break;
                    case KeyNotFoundException e:
                        // خطای پیدا نشدن رکورد
                        response.StatusCode = (int)HttpStatusCode.NotFound;
                        responseModel.Message = "اطلاعات مورد نظر یافت نشد.";
                        break;
                    default:
                        // خطای عمومی سرور (Unhandled Exception)
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                        responseModel.Message = "خطای داخلی سرور رخ داده است. لطفا با توسعه دهنده پروژه با شماره 09171279764 تماس بگیرید.";
                        break;
                }

                // ثبت خطا در فایل لاگ سیستم
                _logger.LogError(error, error.Message);

                // تبدیل ساختار Result به JSON و ارسال به کلاینت
                var result = JsonSerializer.Serialize(responseModel, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await response.WriteAsync(result);
            }
        }
    }
}
