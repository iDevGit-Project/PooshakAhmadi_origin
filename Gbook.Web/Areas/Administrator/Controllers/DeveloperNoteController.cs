using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class DeveloperNoteController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeveloperNoteController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [Authorize(Policy = Permissions.DeveloperNotes.Index)]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Policy = Permissions.DeveloperNotes.Index)]
        public async Task<IActionResult> LoadData()
        {
            var notes = await _unitOfWork.Repository<DeveloperNote>().GetAllAsync();

            var data = notes.OrderByDescending(n => n.CreatedAt)
                            .Select(n => new
                            {
                                n.Id,
                                n.Title,
                                n.Description,
                                CreatedAt = n.CreatedAt.ToString("yyyy/MM/dd HH:mm") // تاریخ شمسی در فرانت تبدیل شود بهتر است، اما اینجا ساده‌سازی شده
                            }).ToList();

            return Json(new { data = data });
        }

        [HttpGet]
        [Authorize(Policy = Permissions.DeveloperNotes.Index)]
        public async Task<IActionResult> Details(int id)
        {
            var note = await _unitOfWork.Repository<DeveloperNote>().GetByIdAsync(id);
            if (note == null) return NotFound();

            return PartialView("_Details", note);
        }

        [HttpGet]
        [Authorize(Policy = Permissions.DeveloperNotes.Manage)]
        public async Task<IActionResult> AddOrEdit(int id = 0)
        {
            if (id == 0)
                return PartialView("_AddOrEdit", new DeveloperNote());

            var note = await _unitOfWork.Repository<DeveloperNote>().GetByIdAsync(id);
            if (note == null)
                return NotFound();

            return PartialView("_AddOrEdit", note);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.DeveloperNotes.Manage)]
        public async Task<IActionResult> AddOrEdit(DeveloperNote model)
        {
            if (ModelState.IsValid)
            {
                if (model.Id == 0)
                {
                    await _unitOfWork.Repository<DeveloperNote>().AddAsync(model);
                }
                else
                {
                    var existingNote = await _unitOfWork.Repository<DeveloperNote>().GetByIdAsync(model.Id);
                    if (existingNote == null) return NotFound();

                    existingNote.Title = model.Title;
                    existingNote.Description = model.Description;
                    existingNote.CodeSnippet = model.CodeSnippet;

                    _unitOfWork.Repository<DeveloperNote>().Update(existingNote);
                }

                await _unitOfWork.SaveChangesAsync();

                // تغییر از isValid به success برای هماهنگی با جاوا اسکریپت
                return Json(new { success = true, message = "عملیات با موفقیت انجام شد." });
            }

            // در صورت وجود خطا، فرم را دوباره با خطاها برمی‌گرداند
            return PartialView("_AddOrEdit", model);
        }

        [HttpPost]
        [Authorize(Policy = Permissions.DeveloperNotes.Manage)]
        public async Task<IActionResult> Delete(int id)
        {
            var note = await _unitOfWork.Repository<DeveloperNote>().GetByIdAsync(id);
            if (note == null)
                return Json(new { success = false, message = "آیتم مورد نظر یافت نشد." });

            _unitOfWork.Repository<DeveloperNote>().Delete(note);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "آیتم با موفقیت حذف شد." });
        }

    }
}
