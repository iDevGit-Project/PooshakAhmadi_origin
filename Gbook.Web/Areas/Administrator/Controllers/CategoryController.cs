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

        // ==========================================
        // Create Category - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Create)]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            // ==========================================
            // 1. Validate Model
            // ==========================================

            if (!ModelState.IsValid)
            {
                var errors = string.Join(
                    "، ",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                );

                return Json(new
                {
                    success = false,
                    message = errors
                });
            }

            // ==========================================
            // 2. Normalize Input
            // ==========================================

            var normalizedName = model.Name.Trim();
            var normalizedSlug = model.Slug.Trim();

            // ==========================================
            // 3. Validate Normalized Values
            // ==========================================

            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                return Json(new
                {
                    success = false,
                    message = "نام دسته‌بندی نمی‌تواند خالی باشد."
                });
            }

            if (string.IsNullOrWhiteSpace(normalizedSlug))
            {
                return Json(new
                {
                    success = false,
                    message = "لینک دسته‌بندی (Slug) نمی‌تواند خالی باشد."
                });
            }

            // ==========================================
            // 4. Validate Parent Category
            // ==========================================

            if (!await IsValidCategoryParentAsync(
                null,
                model.ParentCategoryId))
            {
                return Json(new
                {
                    success = false,
                    message = "دسته‌بندی والد انتخاب‌شده معتبر نیست."
                });
            }

            // ==========================================
            // 5. Validate Unique Slug
            // ==========================================

            var slugExists = await _context.Categories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(c => c.Slug == normalizedSlug);

            if (slugExists)
            {
                return Json(new
                {
                    success = false,
                    message = "این لینک (Slug) قبلاً برای دسته‌بندی دیگری ثبت شده است."
                });
            }

            // ==========================================
            // 6. Prepare Normalized Model
            // ==========================================

            model.Name = normalizedName;
            model.Slug = normalizedSlug;

            // ==========================================
            // 7. Map ViewModel To Entity
            // ==========================================

            var category = _mapper.Map<Category>(model);

            // ==========================================
            // 8. Ensure Title And Name Consistency
            // ==========================================

            category.Name = normalizedName;
            category.Title = normalizedName;
            category.Slug = normalizedSlug;

            // ==========================================
            // 9. Set Parent And Active Status
            // ==========================================

            category.ParentCategoryId = model.ParentCategoryId;
            category.IsActive = model.IsActive;

            // ==========================================
            // 10. Save Category
            // ==========================================

            await _unitOfWork
                .Repository<Category>()
                .AddAsync(category);

            await _unitOfWork.SaveChangesAsync();

            // ==========================================
            // 11. Success Response
            // ==========================================

            return Json(new
            {
                success = true,
                message = "دسته‌بندی جدید با موفقیت ثبت شد.",
                id = category.Id,
                text = category.Name
            });
        }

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

        // ==========================================
        // Edit Category - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Edit)]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            // ==========================================
            // 1. Validate Model
            // ==========================================

            if (!ModelState.IsValid)
            {
                var errors = string.Join(
                    "<br/>",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                );

                return Json(new
                {
                    success = false,
                    message = errors
                });
            }

            // ==========================================
            // 2. Find Existing Category
            // ==========================================

            var categoryToUpdate = await _unitOfWork
                .Repository<Category>()
                .GetByIdAsync(model.Id);

            if (categoryToUpdate == null)
            {
                return Json(new
                {
                    success = false,
                    message = "دسته‌بندی مورد نظر یافت نشد."
                });
            }

            // ==========================================
            // 3. Validate Parent Category
            // ==========================================

            if (!await IsValidCategoryParentAsync(
                categoryToUpdate.Id,
                model.ParentCategoryId))
            {
                return Json(new
                {
                    success = false,
                    message = "دسته‌بندی والد نامعتبر است یا باعث ایجاد رابطه حلقه‌ای می‌شود."
                });
            }

            // ==========================================
            // 4. Normalize Input
            // ==========================================

            var normalizedName = model.Name.Trim();
            var normalizedSlug = model.Slug.Trim();

            // ==========================================
            // 5. Validate Unique Slug
            // ==========================================

            var existingCategory = await _unitOfWork
                .Repository<Category>()
                .GetAsync(c =>
                    c.Slug == normalizedSlug &&
                    c.Id != model.Id);

            if (existingCategory != null)
            {
                return Json(new
                {
                    success = false,
                    message = "این لینک (Slug) توسط دسته‌بندی دیگری استفاده شده است."
                });
            }

            // ==========================================
            // 6. Update Category
            // ==========================================

            categoryToUpdate.Name = normalizedName;
            categoryToUpdate.Title = normalizedName;
            categoryToUpdate.Slug = normalizedSlug;
            categoryToUpdate.ParentCategoryId =model.ParentCategoryId;
            categoryToUpdate.IsActive =model.IsActive;

            // ==========================================
            // 7. Save Changes
            // ==========================================

            _unitOfWork
                .Repository<Category>()
                .Update(categoryToUpdate);

            await _unitOfWork.SaveChangesAsync();

            // ==========================================
            // 8. Success Response
            // ==========================================

            return Json(new
            {
                success = true,
                message = "تغییرات دسته‌بندی با موفقیت ذخیره شد."
            });
        }

        // ==========================================
        // Delete Category - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Delete(int id, int? newParentId = null, bool moveToRoot = false)
        {
            // ==========================================
            // 1. Validate Category Id
            // ==========================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه دسته‌بندی معتبر نیست."
                });
            }

            // ==========================================
            // 2. Find Category
            // ==========================================

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return Json(new
                {
                    success = false,
                    message = "دسته‌بندی مورد نظر یافت نشد."
                });
            }

            // ==========================================
            // 3. Validate Transfer Options
            // ==========================================

            if (moveToRoot && newParentId.HasValue)
            {
                return Json(new
                {
                    success = false,
                    message = "انتقال به دسته اصلی و انتخاب والد جدید نباید هم‌زمان انجام شوند."
                });
            }

            // ==========================================
            // 4. Protect Linked Products
            // ==========================================

            var hasLinkedProducts = await _context.Categories
                .IgnoreQueryFilters()
                .Where(c => c.Id == id)
                .SelectMany(c => c.Products)
                .IgnoreQueryFilters()
                .AnyAsync();

            if (hasLinkedProducts)
            {
                return Json(new
                {
                    success = false,
                    message = "این دسته‌بندی دارای محصول است. ابتدا محصولات مرتبط را به دسته‌بندی دیگری منتقل کنید."
                });
            }

            // ==========================================
            // 5. Load Direct Subcategories
            // ==========================================

            var children = await _context.Categories
                .Where(c => c.ParentCategoryId == id)
                .ToListAsync();

            bool hasChildren = children.Count > 0;

            // ==========================================
            // 6. Validate Transfer Destination
            // ==========================================

            if (hasChildren)
            {
                if (!moveToRoot && !newParentId.HasValue)
                {
                    return Json(new
                    {
                        success = false,
                        requiresNewParent = true,
                        message = "این دسته‌بندی دارای زیردسته است. لطفاً مقصد انتقال زیردسته‌ها را مشخص کنید."
                    });
                }

                if (newParentId.HasValue)
                {
                    bool isValidParent =
                        await IsValidCategoryParentAsync(
                            category.Id,
                            newParentId);

                    if (!isValidParent)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "دسته‌بندی مقصد معتبر نیست یا باعث ایجاد رابطه حلقه‌ای می‌شود."
                        });
                    }
                }
            }

            // ==========================================
            // 7. Validate Optional Destination
            // ==========================================

            if (!hasChildren && newParentId.HasValue)
            {
                return Json(new
                {
                    success = false,
                    message = "این دسته‌بندی زیردسته‌ای برای انتقال ندارد."
                });
            }

            // ==========================================
            // 8. Transfer Direct Subcategories
            // ==========================================

            foreach (var child in children)
            {
                child.ParentCategoryId =
                    moveToRoot ? null : newParentId;

                // EF Core tracks these entities.
                // No explicit Update call is required.
            }

            // ==========================================
            // 9. Logical Delete
            // ==========================================

            _unitOfWork
                .Repository<Category>()
                .Delete(category);

            // ==========================================
            // 10. Save All Changes
            // ==========================================

            try
            {
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Json(new
                {
                    success = false,
                    message = "اطلاعات دسته‌بندی توسط کاربر دیگری تغییر کرده است. صفحه را به‌روزرسانی کنید."
                });
            }
            catch (DbUpdateException)
            {
                return Json(new
                {
                    success = false,
                    message = "ذخیره تغییرات امکان‌پذیر نبود. ارتباط دسته‌بندی با سایر اطلاعات فروشگاه را بررسی کنید."
                });
            }

            // ==========================================
            // 11. Success Response
            // ==========================================

            return Json(new
            {
                success = true,
                message = hasChildren
                    ? "دسته‌بندی حذف شد و زیردسته‌های آن به مقصد انتخاب‌شده منتقل شدند."
                    : "دسته‌بندی با موفقیت به زباله‌دان منتقل شد."
            });
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //[Authorize(Policy = Permissions.Categories.Delete)]
        //public async Task<IActionResult> Delete(int id, int? newParentId = null, bool moveToRoot = false)
        //{
        //    var categories = await _unitOfWork.Repository<Category>().GetAllAsync(includeProperties: "SubCategories");
        //    var category = categories.FirstOrDefault(c => c.Id == id);

        //    if (category == null)
        //    {
        //        return Json(new { success = false, message = "دسته‌بندی مورد نظر یافت نشد." });
        //    }

        //    bool hasChildren = category.SubCategories != null && category.SubCategories.Any();

        //    if (hasChildren)
        //    {
        //        if (!moveToRoot && newParentId == null)
        //        {
        //            return Json(new { success = false, message = "لطفاً دسته‌بندی جایگزین را انتخاب کنید یا گزینه انتقال به دسته اصلی را فعال نمایید." });
        //        }

        //        foreach (var child in category.SubCategories)
        //        {
        //            child.ParentCategoryId = moveToRoot ? null : newParentId;
        //            _unitOfWork.Repository<Category>().Update(child);
        //        }
        //    }

        //    _unitOfWork.Repository<Category>().Delete(category);
        //    await _unitOfWork.SaveChangesAsync();

        //    return Json(new { success = true, message = "دسته‌بندی با موفقیت حذف شد و زیردسته‌ها تعیین تکلیف شدند." });
        //}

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
        // ==========================================
        // Restore Category - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Restore(int id, int? newParentId = null, bool moveToRoot = false)
        {
            // ==========================================
            // 1. Validate Category Id
            // ==========================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه دسته‌بندی معتبر نیست."
                });
            }

            // ==========================================
            // 2. Find Category Including Deleted Records
            // ==========================================

            var category = await _context.Categories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return Json(new
                {
                    success = false,
                    message = "دسته‌بندی مورد نظر یافت نشد."
                });
            }

            // ==========================================
            // 3. Check Current Delete Status
            // ==========================================

            if (!category.IsDeleted)
            {
                return Json(new
                {
                    success = false,
                    message = "این دسته‌بندی قبلاً بازیابی شده است."
                });
            }

            // ==========================================
            // 4. Validate Transfer Options
            // ==========================================

            if (moveToRoot && newParentId.HasValue)
            {
                return Json(new
                {
                    success = false,
                    message = "انتقال به دسته اصلی و انتخاب والد جدید نباید هم‌زمان انتخاب شوند."
                });
            }

            // ==========================================
            // 5. Determine Final Parent
            // ==========================================

            int? finalParentId;

            if (moveToRoot)
            {
                finalParentId = null;
            }
            else if (newParentId.HasValue)
            {
                finalParentId = newParentId.Value;
            }
            else
            {
                finalParentId = category.ParentCategoryId;
            }

            // ==========================================
            // 6. Validate Parent Hierarchy
            // ==========================================

            bool isValidParent =
                await IsValidCategoryParentAsync(
                    category.Id,
                    finalParentId);

            if (!isValidParent)
            {
                return Json(new
                {
                    success = false,
                    requiresNewParent = true,
                    message = "والد قبلی این دسته‌بندی معتبر یا فعال نیست. لطفاً والد جدیدی انتخاب کنید یا دسته‌بندی را به ریشه منتقل کنید."
                });
            }

            // ==========================================
            // 7. Restore Category
            // ==========================================

            category.ParentCategoryId = finalParentId;

            category.IsDeleted = false;

            category.IsActive = true;

            category.DeletedAt = null;

            // ==========================================
            // 8. Save Changes
            // ==========================================

            try
            {
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Json(new
                {
                    success = false,
                    message = "اطلاعات دسته‌بندی تغییر کرده است. لطفاً صفحه را به‌روزرسانی کنید."
                });
            }
            catch (DbUpdateException)
            {
                return Json(new
                {
                    success = false,
                    message = "بازیابی دسته‌بندی امکان‌پذیر نبود. اطلاعات والد و ارتباطات را بررسی کنید."
                });
            }

            // ==========================================
            // 9. Success Response
            // ==========================================

            return Json(new
            {
                success = true,
                message = "دسته‌بندی با موفقیت بازیابی شد و به فهرست اصلی بازگشت."
            });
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

        // ==========================================
        // Get Valid Categories For Transfer
        // ==========================================

        [HttpGet]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> GetCategoriesForTransfer(int excludeId)
        {
            // ==========================================
            // 1. Validate Id
            // ==========================================

            if (excludeId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "شناسه دسته‌بندی معتبر نیست."
                });
            }

            // ==========================================
            // 2. Load All Categories
            // ==========================================

            var categories = await _context.Categories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.ParentCategoryId,
                    c.IsActive,
                    c.IsDeleted
                })
                .ToListAsync();

            // ==========================================
            // 3. Build Lookup
            // ==========================================

            var categoryLookup = categories.ToDictionary(
                c => c.Id
            );

            // ==========================================
            // 4. Validate Candidate
            // ==========================================

            bool IsValidCandidate(int candidateId)
            {
                var visited = new HashSet<int>();

                int? currentId = candidateId;

                while (currentId.HasValue)
                {
                    int id = currentId.Value;

                    // Cannot transfer into the source category
                    // or any of its descendants.
                    if (id == excludeId)
                        return false;

                    // Reject circular relationships
                    if (!visited.Add(id))
                        return false;

                    if (!categoryLookup.TryGetValue(
                        id,
                        out var category))
                    {
                        return false;
                    }

                    // Candidate and its ancestors
                    // must be active and not deleted.
                    if (category.IsDeleted || !category.IsActive)
                        return false;

                    currentId = category.ParentCategoryId;
                }

                return true;
            }

            // ==========================================
            // 5. Filter Valid Destinations
            // ==========================================

            var validCategories = categories
                .Where(c =>
                    c.Id != excludeId &&
                    c.IsActive &&
                    !c.IsDeleted &&
                    IsValidCandidate(c.Id))
                .OrderBy(c => c.Name)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name
                })
                .ToList();

            // ==========================================
            // 6. Return JSON
            // ==========================================

            return Json(validCategories);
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

        // ==========================================
        // Validate Category Parent Hierarchy
        // ==========================================

        private async Task<bool> IsValidCategoryParentAsync(int? categoryId, int? parentCategoryId)
        {
            // Root category
            if (!parentCategoryId.HasValue)
                return true;

            // ==========================================
            // 1. Load Active Categories
            // ==========================================

            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new
                {
                    c.Id,
                    c.ParentCategoryId
                })
                .ToListAsync();

            // ==========================================
            // 2. Build Parent Lookup
            // ==========================================

            var categoryParents = categories.ToDictionary(
                c => c.Id,
                c => c.ParentCategoryId
            );

            // ==========================================
            // 3. Detect Invalid Relationships
            // ==========================================

            var visited = new HashSet<int>();

            int? currentParentId = parentCategoryId;

            while (currentParentId.HasValue)
            {
                int currentId = currentParentId.Value;

                // Prevent assigning category to itself
                if (categoryId.HasValue &&
                    currentId == categoryId.Value)
                {
                    return false;
                }

                // Prevent circular relationships
                if (!visited.Add(currentId))
                {
                    return false;
                }

                // Parent must exist, be active and not deleted
                if (!categoryParents.TryGetValue(
                    currentId,
                    out int? nextParentId))
                {
                    return false;
                }

                currentParentId = nextParentId;
            }

            return true;
        }
    }
}
