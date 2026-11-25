    using Gbook.Application.DTOs;
using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Gbook.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        // ==========================================
        // GET: api/Profile/me
        // Current authenticated user only
        // ==========================================

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var userId = User.GetUserId();

            if (userId <= 0)
            {
                return Unauthorized(new
                {
                    Message = "احراز هویت کاربر معتبر نیست."
                });
            }

            var profile =
                await _profileService.GetProfileAsync(userId);

            if (profile == null)
            {
                return NotFound(new
                {
                    Message = "حساب کاربری یافت نشد یا غیرفعال است."
                });
            }

            return Ok(profile);
        }

        // ==========================================
        // PUT: api/Profile/update
        // Current authenticated user only
        // ==========================================

        [HttpPut("update")]
        public async Task<IActionResult> UpdateProfile(
            [FromBody] UpdateProfileDto dto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var userId = User.GetUserId();

            if (userId <= 0)
            {
                return Unauthorized(new
                {
                    Message = "احراز هویت کاربر معتبر نیست."
                });
            }

            var isSuccess =
                await _profileService.UpdateProfileAsync(
                    userId,
                    dto);

            if (!isSuccess)
            {
                return BadRequest(new
                {
                    Message = "به‌روزرسانی اطلاعات حساب امکان‌پذیر نیست."
                });
            }

            return Ok(new
            {
                Message = "اطلاعات حساب کاربری با موفقیت به‌روزرسانی شد."
            });
        }
    }
}
