using AutoMapper;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class CategoryController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public CategoryController(IUnitOfWork unitOfWork, IMapper mapper, ApplicationDbContext context)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _context = context;
        }

        // --------------------------------------------------
        // 1. اکشن اصلی (نمایش دسته‌بندی‌های موجود و حذف نشده)
        // --------------------------------------------------
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> Index()
        {
            // دریافت تعداد رکوردهای زباله‌دان برای لود اولیه
            int trashCount = await _context.Categories.IgnoreQueryFilters().CountAsync(c => c.IsDeleted);
            ViewBag.TrashCount = trashCount;

            var activeCategories = await _unitOfWork.Repository<Category>()
                .GetAllAsync(
                    filter: c => c.IsDeleted == false,
                    includeProperties: "ParentCategory,SubCategories"
                );

            var sortedList = new List<CategoryListViewModel>();
            FlattenCategories(activeCategories, null, 0, sortedList);

            ViewBag.ParentCategories = sortedList.Where(c => c.Depth == 0).ToList();

            return View();
        }

        //[Authorize(Policy = Permissions.Categories.View)]
        //public async Task<IActionResult> Index()
        //{
        //    // فقط برای پر کردن دراپ‌دان فیلتر والد در هدر صفحه
        //    var activeCategories = await _unitOfWork.Repository<Category>()
        //        .GetAllAsync(
        //            filter: c => c.IsDeleted == false,
        //            includeProperties: "ParentCategory,SubCategories"
        //        );

        //    var sortedList = new List<CategoryListViewModel>();
        //    FlattenCategories(activeCategories, null, 0, sortedList);

        //    ViewBag.ParentCategories = sortedList.Where(c => c.Depth == 0).ToList();

        //    // بدون پاس دادن Model صفحه را لود می‌کنیم
        //    return View();
        //}

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> LoadCategories()
        {
            var activeCategories = await _unitOfWork.Repository<Category>()
                .GetAllAsync(
                    filter: c => c.IsDeleted == false,
                    includeProperties: "ParentCategory,SubCategories"
                );

            var sortedList = new List<CategoryListViewModel>();
            FlattenCategories(activeCategories, null, 0, sortedList);

            // ارسال داده‌ها به صورت JSON برای DataTable
            return Json(new { data = sortedList });
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.Create)]
        public async Task<IActionResult> Create()
        {
            var model = new CategoryFormViewModel
            {
                IsActive = true,
                AvailableParentCategories = await GetCategorySelectListAsync()
            };
            return PartialView("_Create", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Create)]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingCategory = await _unitOfWork.Repository<Category>().GetAsync(c => c.Slug == model.Slug);
                if (existingCategory != null)
                {
                    return Json(new { success = false, message = "این لینک (Slug) قبلاً استفاده شده است." });
                }

                var category = _mapper.Map<Category>(model);
                await _unitOfWork.Repository<Category>().AddAsync(category);
                await _unitOfWork.SaveChangesAsync();

                // تغییر اینجا: پاس دادن id و نام رکورد جدید
                return Json(new
                {
                    success = true,
                    message = "دسته‌بندی جدید با موفقیت ثبت شد.",
                    id = category.Id, // اطمینان حاصل کنید که Id پس از SaveChanges پر می‌شود
                    text = category.Name
                });
            }

            var errors = string.Join("<br/>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return Json(new { success = false, message = errors });
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //[Authorize(Policy = Permissions.Categories.Create)]
        //public async Task<IActionResult> Create(CategoryFormViewModel model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        var existingCategory = await _unitOfWork.Repository<Category>().GetAsync(c => c.Slug == model.Slug);
        //        if (existingCategory != null)
        //        {
        //            return Json(new { success = false, message = "این لینک (Slug) قبلاً استفاده شده است." });
        //        }

        //        var category = _mapper.Map<Category>(model);
        //        await _unitOfWork.Repository<Category>().AddAsync(category);
        //        await _unitOfWork.SaveChangesAsync();

        //        return Json(new { success = true, message = "دسته‌بندی جدید با موفقیت ثبت شد." });
        //    }

        //    var errors = string.Join("<br/>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        //    return Json(new { success = false, message = errors });
        //}

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.Edit)]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
            if (category == null) return Json(new { success = false, message = "دسته‌بندی مورد نظر یافت نشد." });

            var model = new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                IsActive = category.IsActive,
                ParentCategoryId = category.ParentCategoryId,
                AvailableParentCategories = await GetCategorySelectListAsync(category.Id)
            };
            return PartialView("_Edit", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Edit)]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingCategory = await _unitOfWork.Repository<Category>()
                    .GetAsync(c => c.Slug == model.Slug && c.Id != model.Id);

                if (existingCategory != null)
                {
                    return Json(new { success = false, message = "این لینک (Slug) توسط دسته‌بندی دیگری استفاده شده است." });
                }

                var categoryToUpdate = await _unitOfWork.Repository<Category>().GetByIdAsync(model.Id);
                if (categoryToUpdate == null)
                {
                    return Json(new { success = false, message = "دسته‌بندی مورد نظر یافت نشد." });
                }

                categoryToUpdate.Name = model.Name;
                categoryToUpdate.Slug = model.Slug;
                categoryToUpdate.ParentCategoryId = model.ParentCategoryId;
                categoryToUpdate.IsActive = model.IsActive;

                _unitOfWork.Repository<Category>().Update(categoryToUpdate);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "تغییرات دسته‌بندی با موفقیت ویرایش شد." });
            }

            var errors = string.Join("<br/>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return Json(new { success = false, message = errors });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Delete(int id, int? newParentId = null, bool moveToRoot = false)
        {
            var categories = await _unitOfWork.Repository<Category>().GetAllAsync(includeProperties: "SubCategories");
            var category = categories.FirstOrDefault(c => c.Id == id);

            if (category == null)
            {
                return Json(new { success = false, message = "دسته‌بندی مورد نظر یافت نشد." });
            }

            bool hasChildren = category.SubCategories != null && category.SubCategories.Any();

            if (hasChildren)
            {
                if (!moveToRoot && newParentId == null)
                {
                    return Json(new { success = false, message = "لطفاً دسته‌بندی جایگزین را انتخاب کنید یا گزینه انتقال به دسته اصلی را فعال نمایید." });
                }

                foreach (var child in category.SubCategories)
                {
                    child.ParentCategoryId = moveToRoot ? null : newParentId;
                    _unitOfWork.Repository<Category>().Update(child);
                }
            }

            _unitOfWork.Repository<Category>().Delete(category);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "دسته‌بندی با موفقیت حذف شد و زیردسته‌ها تعیین تکلیف شدند." });
        }

        // --------------------------------------------------
        // 2. اکشن زباله‌دان (نمایش موارد حذف شده) - اصلاح شد
        // --------------------------------------------------
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> Trash()
        {
            // استفاده از _context برای غیرفعال کردن فیلترهای سراسری
            var deletedCategories = await _context.Categories
                .IgnoreQueryFilters()
                .Include(c => c.ParentCategory)
                .Where(c => c.IsDeleted == true)
                .ToListAsync();

            return View(deletedCategories);
        }

        // --------------------------------------------------
        // 3. اکشن بازیابی (Restore) با Ajax - اصلاح شد
        // --------------------------------------------------
        [HttpPost]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Restore(int id, int? newParentId = null, bool moveToRoot = false)
        {
            // رکورد حذف شده با Context پیدا می‌شود و والد آن نیز Include (بارگذاری) می‌شود تا وضعیتش چک شود
            var category = await _context.Categories
                .IgnoreQueryFilters()
                .Include(c => c.ParentCategory)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return Json(new { success = false, message = "دسته‌بندی یافت نشد." });
            }

            // سناریوی 3 (Edge Case): اگر دسته دارای والد باشد و والد آن نیز حذف شده باشد
            if (category.ParentCategoryId != null && category.ParentCategory != null && category.ParentCategory.IsDeleted == true)
            {
                // اگر کاربر هنوز والد جدیدی انتخاب نکرده و گزینه انتقال به ریشه را هم نزده است
                if (newParentId == null && !moveToRoot)
                {
                    return Json(new
                    {
                        success = false,
                        requiresNewParent = true,
                        message = "والد این دسته‌بندی در زباله‌دان است. لطفاً تکلیف والد جدید را مشخص کنید."
                    });
                }
            }

            // اعمال تغییرات درخواستی کاربر (انتقال به ریشه یا انتخاب والد جدید)
            if (moveToRoot)
            {
                category.ParentCategoryId = null;
            }
            else if (newParentId.HasValue)
            {
                category.ParentCategoryId = newParentId.Value;
            }

            category.IsDeleted = false;
            category.IsActive = true;

            // ذخیره تغییرات
            _context.Categories.Update(category);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "دسته‌بندی با موفقیت بازیابی شد و به لیست اصلی بازگشت." });
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> GetDeletedCategories()
        {
            // اصلاح شده جهت دور زدن فیلتر سراسری IsDeleted
            var deletedCategories = await _context.Categories
                .IgnoreQueryFilters()
                .Include(c => c.ParentCategory)
                .Where(c => c.IsDeleted == true)
                .ToListAsync();

            // اصلاح نام پراپرتی از Title به Name
            var data = deletedCategories.Select(c => new {
                id = c.Id,
                title = c.Name,
                parentTitle = c.ParentCategory != null ? c.ParentCategory.Name : "---"
            }).ToList();

            return Json(data);
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> GetCategoriesForTransfer(int excludeId)
        {
            var categories = await _unitOfWork.Repository<Category>().GetAllAsync();
            var filteredCategories = categories
                .Where(c => c.Id != excludeId)
                .Select(c => new { id = c.Id, name = c.Name })
                .ToList();

            return Json(filteredCategories);
        }

        // --------------------------------------------------
        // دریافت تعداد رکوردهای موجود در زباله‌دان
        // --------------------------------------------------
        [HttpGet]
        [Authorize(Policy = Permissions.Categories.GetDeletedCount)]
        public async Task<IActionResult> GetDeletedCount()
        {
            var count = await _context.Categories.IgnoreQueryFilters().CountAsync(c => c.IsDeleted);
            return Json(new { count = count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
                if (category == null)
                {
                    return Json(new { success = false, message = "دسته‌بندی مورد نظر یافت نشد." });
                }

                category.IsActive = !category.IsActive;
                _unitOfWork.Repository<Category>().Update(category);

                if (!category.IsActive)
                {
                    await DeactivateSubCategoriesAsync(category.Id);
                }

                await _unitOfWork.SaveChangesAsync();

                string stateMessage = category.IsActive ? "فعال" : "غیرفعال";
                return Json(new { success = true, message = $"دسته‌بندی با موفقیت {stateMessage} شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در عملیات رخ داد." });
            }
        }

        private async Task DeactivateSubCategoriesAsync(int parentId)
        {
            var children = await _unitOfWork.Repository<Category>()
                .GetAllAsync(c => c.ParentCategoryId == parentId);

            foreach (var child in children)
            {
                if (child.IsActive)
                {
                    child.IsActive = false;
                    _unitOfWork.Repository<Category>().Update(child);
                    await DeactivateSubCategoriesAsync(child.Id);
                }
            }
        }

        private void FlattenCategories(IEnumerable<Category> allCategories, int? parentId, int depth, List<CategoryListViewModel> result, string rootCategoryName = null)
        {
            var children = allCategories.Where(c => c.ParentCategoryId == parentId).ToList();

            foreach (var child in children)
            {
                var viewModel = _mapper.Map<CategoryListViewModel>(child);
                string currentRootName = (depth == 0) ? child.Name : rootCategoryName;

                viewModel.Depth = depth;
                viewModel.ParentCategoryName = child.ParentCategory?.Name;
                viewModel.RootCategoryName = currentRootName;
                viewModel.HasChildren = child.SubCategories != null && child.SubCategories.Any();

                result.Add(viewModel);

                FlattenCategories(allCategories, child.Id, depth + 1, result, currentRootName);
            }
        }

        private async Task PopulateCategoriesDropDownListAsync(int? selectedParentId = null, int? currentCategoryId = null)
        {
            var categories = await _unitOfWork.Repository<Category>().GetAllAsync();
            if (currentCategoryId.HasValue)
            {
                categories = categories.Where(c => c.Id != currentCategoryId.Value).ToList();
            }
            ViewBag.ParentCategories = new SelectList(categories, "Id", "Name", selectedParentId);
        }

        private async Task<List<SelectListItem>> GetCategorySelectListAsync(int? excludeId = null)
        {
            var categories = await _unitOfWork.Repository<Category>().GetAllAsync();

            if (excludeId.HasValue)
            {
                categories = categories.Where(c => c.Id != excludeId.Value).ToList();
            }

            var selectList = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "--- دسته اصلی (بدون والد) ---" }
            };

            selectList.AddRange(categories.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            }));

            return selectList;
        }

        private void GenerateCategoryHierarchy(IEnumerable<Category> allCategories, int? parentId, string prefix, List<SelectListItem> result, int? excludeId)
        {
            var children = allCategories.Where(c => c.ParentCategoryId == parentId && c.Id != excludeId).ToList();

            foreach (var child in children)
            {
                // اصلاح Title به Name
                string currentName = string.IsNullOrEmpty(prefix) ? child.Name : $"{prefix} -> {child.Name}";
                result.Add(new SelectListItem { Value = child.Id.ToString(), Text = currentName });
                GenerateCategoryHierarchy(allCategories, child.Id, currentName, result, excludeId);
            }
        }
    }
}
