using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Application.DTOs.Auth
{
    public class AdminLoginStepOneResponseDto
    {
        public int UserId { get; set; }
        public bool RequiresPassword { get; set; }
    }
}
