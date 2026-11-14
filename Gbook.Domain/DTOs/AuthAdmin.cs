using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.DTOs
{
    public class AdminLoginRequestDto
    {
        [Required(ErrorMessage = "نام کاربری الزامی است.")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "کلمه عبور الزامی است.")]
        public string Password { get; set; }
    }
}
