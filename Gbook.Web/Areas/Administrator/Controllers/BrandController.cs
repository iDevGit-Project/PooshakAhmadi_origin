using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class BrandController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _context;

        public BrandController(IUnitOfWork unitOfWork, ApplicationDbContext context)
        {
            _unitOfWork = unitOfWork;
            _context = context;
        }

        // 1. نمایش صفحه اصلی
        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> Index()
        {
            int trashCount = await _unitOfWork.Repository<Brand>()
                                              .GetQueryable()
                                              .IgnoreQueryFilters()
                                              .CountAsync(x => x.IsDeleted);

            ViewBag.TrashCount = trashCount;

            return View();
        }

        // 2. دریافت لیست برندها برای جدول (Ajax)
        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> LoadBrands()
        {
            // دریافت تمام برندهایی که حذف منطقی نشده‌اند
            var brands = await _unitOfWork.Repository<Brand>().GetAllAsync();
            return Json(new { data = brands });
        }

        // 3. فراخوانی فرم ثبت / ویرایش داخل مودال (Get)
        [HttpGet]
        [Authorize(Policy = Permissions.Brands.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(int id = 0)
        {
            string viewPath = "~/Areas/Administrator/Views/Brand/_BrandForm.cshtml";

            if (id == 0)
            {
                return PartialView(viewPath, new BrandViewModel { IsActive = true });
            }

            var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
            if (brand == null)
            {
                return NotFound("برند مورد نظر یافت نشد.");
            }

            var viewModel = new BrandViewModel
            {
                Id = brand.Id,
                Title = brand.Title,
                IsActive = brand.IsActive
            };

            return PartialView(viewPath, viewModel);
        }

        // 4. عملیات ذخیره (ثبت / ویرایش) از طریق Ajax (Post)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Brands.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(BrandViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    string titleToCheck = model.Title.Trim();
                    var allBrands = await _unitOfWork.Repository<Brand>().GetAllAsync();
                    bool isDuplicate = allBrands.Any(b => b.Title.Trim() == titleToCheck && b.Id != model.Id);

                    if (isDuplicate)
                    {
                        return Json(new { success = false, message = $"برند '{titleToCheck}' در سیستم ثبت شده است!" });
                    }

                    int savedId = model.Id;
                    string savedTitle = titleToCheck;

                    if (model.Id == 0)
                    {
                        var brand = new Brand
                        {
                            Title = titleToCheck,
                            IsActive = model.IsActive
                        };
                        await _unitOfWork.Repository<Brand>().AddAsync(brand);
                        await _unitOfWork.SaveChangesAsync(); // ذخیره برای گرفتن Id جدید
                        savedId = brand.Id;
                    }
                    else
                    {
                        var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(model.Id);
                        if (brand == null) return Json(new { success = false, message = "برند مورد نظر یافت نشد!" });

                        brand.Title = titleToCheck;
                        brand.IsActive = model.IsActive;
                        _unitOfWork.Repository<Brand>().Update(brand);
                        await _unitOfWork.SaveChangesAsync();
                    }

                    // تغییر اینجا: پاس دادن id و نام رکورد ثبت شده
                    return Json(new
                    {
                        success = true,
                        message = "اطلاعات با موفقیت ذخیره شد.",
                        id = savedId,
                        text = savedTitle
                    });
                }
                catch (System.Exception ex)
                {
                    return Json(new { success = false, message = "خطایی در هنگام ذخیره اطلاعات رخ داد. لطفاً مجدداً تلاش کنید." });
                }
            }
            return Json(new { success = false, message = "اطلاعات وارد شده نامعتبر است. لطفاً فرم را بررسی کنید." });
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Brands.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
                if (brand == null) return Json(new { success = false, message = "رکورد مورد نظر یافت نشد!" });

                brand.IsActive = !brand.IsActive;
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();

                string statusMsg = brand.IsActive ? "فعال" : "غیرفعال";
                return Json(new { success = true, message = $"وضعیت برند با موفقیت {statusMsg} شد." });
            }
            catch (System.Exception)
            {
                return Json(new { success = false, message = "خطا در تغییر وضعیت رکورد!" });
            }
        }

        // 6. انتقال به زباله‌دان (Soft Delete)
        [HttpPost]
        [Authorize(Policy = Permissions.Brands.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(id);
                if (brand == null) return Json(new { success = false, message = "رکورد یافت نشد!" });

                brand.IsDeleted = true; // انتقال به زباله‌دان
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "برند با موفقیت به زباله‌دان منتقل شد." });
            }
            catch (System.Exception)
            {
                return Json(new { success = false, message = "خطایی در انجام عملیات رخ داد!" });
            }
        }

        // 7. لود اطلاعات زباله‌دان
        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> GetDeletedBrands()
        {
            var deletedBrands = await _context.Brands
            //var deletedBrands = await _context.Set<Brand>()
            .IgnoreQueryFilters()
                .Where(b => b.IsDeleted)
                .Select(b => new { id = b.Id, title = b.Title }) // استفاده از title به جای name
                .ToListAsync();

            return Json(deletedBrands);
        }

        // 7.  فقط تعداد برندهای حذف شده (Soft Delete) را برگرداند.
        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> GetDeletedCount()
        {
            // اضافه شدن IgnoreQueryFilters برای اعمال نشدن فیلترهای سراسری
            var count = await _context.Brands.IgnoreQueryFilters().CountAsync(b => b.IsDeleted);
            return Json(new { count = count });
        }

        // 8. بازگردانی رکورد
        [HttpPost]
        [Authorize(Policy = Permissions.Brands.Restore)]
        public async Task<IActionResult> Restore(int id)
        {
            try
            {
                var brand = await _context.Brands.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id);
                if (brand == null) return Json(new { success = false, message = "رکورد یافت نشد!" });

                brand.IsDeleted = false; // خروج از زباله‌دان
                _unitOfWork.Repository<Brand>().Update(brand);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "برند با موفقیت بازگردانی شد." });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message }); // نمایش متن خطا برای دیباگ
            }
            //catch (System.Exception)
            //{

            //    return Json(new { success = false, message = "خطا در بازگردانی اطلاعات!" });
            //}
        }
    }
}