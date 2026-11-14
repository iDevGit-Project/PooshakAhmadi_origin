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

    //[Area("Administrator")]
    //[Authorize]
    //public class ProfileController : Controller
    //{
    //    private readonly UserManager<ApplicationUser> _userManager;

    //    public ProfileController(UserManager<ApplicationUser> userManager)
    //    {
    //        _userManager = userManager;
    //    }

    //    // GET: /Administrator/Profile/EditProfile
    //    [HttpGet]
    //    public async Task<IActionResult> EditProfile()
    //    {
    //        var user = await _userManager.GetUserAsync(User);
    //        if (user == null)
    //        {
    //            // برای نمایش خطا در مودال، یک PartialView خطا برمی‌گردانیم
    //            return PartialView("_ErrorPartial", "کاربر یافت نشد.");
    //        }

    //        // --- نقطه‌ی اصلاح شده ---
    //        // مدل را با مقادیر FirstName و LastName پر می‌کنیم
    //        var model = new UpdateProfileViewModel
    //        {
    //            FirstName = user.FirstName,
    //            LastName = user.LastName,
    //            Email = user.Email
    //        };

    //        // PartialView فرم ویرایش را همراه با مدل به کلاینت برمی‌گردانیم
    //        return PartialView("_EditProfilePartial", model);
    //    }

    //    // POST: /Administrator/Profile/EditProfile
    //    [HttpPost]
    //    [ValidateAntiForgeryToken]
    //    public async Task<IActionResult> EditProfile(UpdateProfileViewModel model)
    //    {
    //        if (!ModelState.IsValid)
    //        {
    //            var errors = ModelState.Values.SelectMany(v => v.Errors)
    //                                        .Select(e => e.ErrorMessage)
    //                                        .ToList();
    //            return Json(new { success = false, errors = errors });
    //        }

    //        var user = await _userManager.GetUserAsync(User);
    //        if (user == null)
    //        {
    //            return Json(new { success = false, message = "نشست شما خاتمه یافته است. لطفاً دوباره وارد شوید." });
    //        }

    //        // بررسی اینکه ایمیل جدید توسط کاربر دیگری استفاده نشده باشد
    //        var existingUser = await _userManager.FindByEmailAsync(model.Email);
    //        if (existingUser != null && existingUser.Id != user.Id)
    //        {
    //            return Json(new { success = false, message = "این ایمیل قبلاً توسط کاربر دیگری ثبت شده است." });
    //        }

    //        user.FirstName = model.FirstName;
    //        user.LastName = model.LastName;
    //        user.Email = model.Email;

    //        // اگر منطق برنامه شما ایجاب می‌کند که UserName هم با Email یکی باشد، این خط را اضافه کنید
    //        // user.UserName = model.Email;

    //        var result = await _userManager.UpdateAsync(user);

    //        if (result.Succeeded)
    //        {
    //            return Json(new
    //            {
    //                success = true,
    //                message = "اطلاعات شما با موفقیت بروزرسانی شد.",
    //                newFullName = $"{user.FirstName} {user.LastName}",
    //                newEmail = user.Email
    //            });
    //        }

    //        var identityErrors = result.Errors.Select(e => e.Description).ToList();
    //        return Json(new { success = false, errors = identityErrors });
    //    }
    //}

    [Route("api/[controller]")]
    [ApiController]
    
    public class ProfileController : ControllerBase
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            // استخراج ID کاربری که توکن متعلق به اوست
            var userId = User.GetUserId();

            var profile = await _profileService.GetProfileAsync(userId);
            if (profile == null)
                return NotFound(new { Message = "کاربر یافت نشد." });

            return Ok(profile);
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.GetUserId();

            var isSuccess = await _profileService.UpdateProfileAsync(userId, dto);
            if (!isSuccess)
                return BadRequest(new { Message = "خطا در بروزرسانی کاربری." });

            return Ok(new { Message = "اطلاعات با موفقیت بروزرسانی شد." });
        }
    }
}
