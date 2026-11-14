using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Common
{
    public class Result<T>
    {
        public bool Succeeded { get; set; }
        public string Message { get; set; }
        public List<string> Errors { get; set; }
        public T Data { get; set; }

        public Result()
        {
        }

        public Result(T data, string message = null)
        {
            Succeeded = true;
            Message = message ?? "عملیات با موفقیت انجام شد.";
            Data = data;
        }

        public Result(string message)
        {
            Succeeded = false;
            Message = message;
        }

        // متدهای کمکی (Factory Methods) برای استفاده سریع‌تر
        public static Result<T> Success(T data, string message = null)
        {
            return new Result<T>(data, message);
        }

        public static Result<T> Failure(string message, List<string> errors = null)
        {
            return new Result<T>
            {
                Succeeded = false,
                Message = message,
                Errors = errors ?? new List<string>()
            };
        }
    }
}
