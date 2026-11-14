using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs
{
    public class ResendAdminTwoFactorDto
    {
        // شناسه کاربری که در مرحله اول لاگین دریافت شده است
        [Required(ErrorMessage = "شناسه کاربر الزامی است.")]
        public int UserId { get; set; }
    }
}
