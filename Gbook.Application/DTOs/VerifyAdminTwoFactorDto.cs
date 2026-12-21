#nullable enable annotations
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs
{
    public class VerifyAdminTwoFactorDto
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "کد تایید باید 6 رقم باشد.")]
        public string Code { get; set; }

        [Required]
        public bool RememberMe { get; set; }
    }

    public class AdminLoginApiResponse
    {
        public bool RequiresTwoFactor { get; set; }
        public string? UserId { get; set; }
    }
}
