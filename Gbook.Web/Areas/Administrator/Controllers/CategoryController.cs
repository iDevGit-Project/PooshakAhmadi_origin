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
using System.Text.RegularExpressions;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    [AutoValidateAntiforgeryToken]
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

        // D.14.9-B.2.3 - Keep existing routes, policies and JSON contracts.
        [HttpGet]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> Index()
        {
            var categories = await ReadHierarchyAsync();
            ViewBag.TrashCount = categories.Count(c => c.IsDeleted);
            ViewBag.ParentCategories = FlattenCategories(categories)
                .Where(c => c.Depth == 0 && c.RootCategoryId == c.Id).ToList();
            return View();
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> LoadCategories()
        {
            try
            {
                var categories = await ReadHierarchyAsync();
                return Json(new
                {
                    data = FlattenCategories(categories),
                    trashCount = categories.Count(c => c.IsDeleted)
                });
            }
            catch (Exception ex)
            {
                LogError(nameof(LoadCategories), ex);
                return StatusCode(500, new { message = "خطا در دریافت فهرست دسته‌بندی‌ها." });
            }
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.Create)]
        public async Task<IActionResult> Create()
        {
            try
            {
                return PartialView("_Create", new CategoryFormViewModel
                {
                    IsActive = true,
                    AvailableParentCategories = await GetCategorySelectListAsync()
                });
            }
            catch (Exception ex)
            {
                LogError("Create GET", ex);
                return StatusCode(500, "خطا در بارگذاری فرم دسته‌بندی.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Create)]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (!TryNormalizeModel(model, true, out var name, out var slug, out var error))
                return Failure(error);

            return await ExecuteMutationAsync("Create POST", async () =>
            {
                var categories = await ReadHierarchyAsync();
                var lookup = categories.ToDictionary(c => c.Id);
                if (!IsValidParent(lookup, null, model.ParentCategoryId, requireActive: true))
                    return Failure("دسته‌بندی والد یا یکی از اجداد آن معتبر و فعال نیست.");

                if (await SlugExistsAsync(slug, 0))
                    return Failure("این لینک (Slug) قبلاً ثبت شده است؛ رکوردهای زباله‌دان نیز بررسی می‌شوند.");
                if (await NameExistsAsync(name, model.ParentCategoryId, 0))
                    return Failure("دسته‌بندی دیگری با این نام در همین شاخه یا زباله‌دان وجود دارد.");

                // Explicit mapping: no unrelated entity property is changed.
                var category = new Category
                {
                    Name = name,
                    Title = name,
                    Slug = slug,
                    ParentCategoryId = model.ParentCategoryId,
                    IsActive = model.IsActive,
                    IsDeleted = false
                };
                await _unitOfWork.Repository<Category>().AddAsync(category);
                await _unitOfWork.SaveChangesAsync();
                // Preserve id/text for Product Quick Add.
                return Json(new { success = true, message = "دسته‌بندی جدید با موفقیت ثبت شد.", id = category.Id, text = category.Name });
            });
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.Edit)]
        public async Task<IActionResult> Edit(int id)
        {
            if (!ModelState.IsValid || id <= 0) return BadRequest("شناسه دسته‌بندی معتبر نیست.");
            try
            {
                var category = await _context.Categories.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
                if (category == null) return NotFound("دسته‌بندی موردنظر یافت نشد.");
                return PartialView("_Edit", new CategoryFormViewModel
                {
                    Id = category.Id,
                    Name = CategoryName(category),
                    Slug = category.Slug,
                    IsActive = category.IsActive,
                    ParentCategoryId = category.ParentCategoryId,
                    AvailableParentCategories = await GetCategorySelectListAsync(category.Id, category.ParentCategoryId)
                });
            }
            catch (Exception ex)
            {
                LogError("Edit GET", ex);
                return StatusCode(500, "خطا در بارگذاری فرم ویرایش دسته‌بندی.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Edit)]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            if (!TryNormalizeModel(model, false, out var name, out var slug, out var error))
                return Failure(error);

            return await ExecuteMutationAsync("Edit POST", async () =>
            {
                var categories = await ReadHierarchyAsync(tracking: true);
                var lookup = categories.ToDictionary(c => c.Id);
                if (!lookup.TryGetValue(model.Id, out var category) || category.IsDeleted)
                    return Failure("دسته‌بندی موردنظر یافت نشد یا در زباله‌دان قرار دارد.");

                bool statusChanged = category.IsActive != model.IsActive;
                bool parentChanged = category.ParentCategoryId != model.ParentCategoryId;
                // Existing inactive children can be edited without forcing a parent move.
                // New parent assignments and active categories require an active ancestor chain.
                if (!IsValidParent(lookup, category.Id, model.ParentCategoryId,
                    requireActive: parentChanged || model.IsActive))
                    return Failure("والد انتخاب‌شده معتبر نیست یا باعث رابطه حلقه‌ای می‌شود.");

                if (!TryGetSubtree(categories, category.Id, out var subtree, ignoreIncomingRootEdge: parentChanged))
                    return Failure("ساختار زیرشاخه دارای رابطه حلقه‌ای است و باید اصلاح شود.");

                if (statusChanged)
                {
                    var authorizationService = HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
                    var permission = await authorizationService.AuthorizeAsync(User, Permissions.Categories.ToggleStatus);
                    if (!permission.Succeeded)
                        return Failure("شما مجوز تغییر وضعیت فعالیت دسته‌بندی را ندارید.");
                    if (!model.IsActive && await HasActiveProductsAsync(subtree))
                        return Failure("امکان غیرفعال‌سازی وجود ندارد؛ در این دسته‌بندی یا زیرشاخه‌های آن محصول فعال وجود دارد.");
                }
                // Do not move an already-inconsistent inactive branch with active descendants.
                if (parentChanged && !model.IsActive && !statusChanged &&
                    (subtree.Any(c => c.Id != category.Id && !c.IsDeleted && c.IsActive) || await HasActiveProductsAsync(subtree)))
                    return Failure("ابتدا وضعیت محصولات و زیردسته‌های فعال این شاخه را تعیین تکلیف کنید.");

                if (await SlugExistsAsync(slug, category.Id))
                    return Failure("این لینک (Slug) قبلاً ثبت شده است؛ رکوردهای زباله‌دان نیز بررسی می‌شوند.");
                if (await NameExistsAsync(name, model.ParentCategoryId, category.Id))
                    return Failure("دسته‌بندی دیگری با این نام در همین شاخه یا زباله‌دان وجود دارد.");

                category.Name = name;
                category.Title = name;
                category.Slug = slug;
                category.ParentCategoryId = model.ParentCategoryId;
                category.IsActive = model.IsActive;
                if (statusChanged && !model.IsActive)
                {
                    foreach (var item in subtree.Where(c => !c.IsDeleted)) item.IsActive = false;
                }
                // Tracked entities: preserve other fields, including legacy ParentId.
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = "تغییرات دسته‌بندی با موفقیت ذخیره شد.", id = category.Id, text = category.Name, isActive = category.IsActive });
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id, bool? isActive = null)
        {
            if (!ModelState.IsValid || id <= 0) return Failure("شناسه یا وضعیت دسته‌بندی معتبر نیست.");
            return await ExecuteMutationAsync(nameof(ToggleStatus), async () =>
            {
                var categories = await ReadHierarchyAsync(tracking: true);
                var lookup = categories.ToDictionary(c => c.Id);
                if (!lookup.TryGetValue(id, out var category) || category.IsDeleted)
                    return Failure("دسته‌بندی موردنظر یافت نشد یا در زباله‌دان قرار دارد.");

                // New client sends the desired state; legacy callers may still toggle.
                bool desired = isActive ?? !category.IsActive;
                if (desired)
                {
                    if (!IsValidParent(lookup, id, category.ParentCategoryId, requireActive: true))
                        return Failure("ابتدا تمام والدهای این دسته‌بندی را فعال کنید و ساختار آن را بررسی کنید.");
                    category.IsActive = true;
                }
                else
                {
                    if (!TryGetSubtree(categories, id, out var subtree))
                        return Failure("ساختار زیرشاخه دارای رابطه حلقه‌ای است و باید اصلاح شود.");
                    if (await HasActiveProductsAsync(subtree))
                        return Failure("امکان غیرفعال‌سازی وجود ندارد؛ در این دسته‌بندی یا زیرشاخه‌های آن محصول فعال وجود دارد.");
                    foreach (var item in subtree.Where(c => !c.IsDeleted)) item.IsActive = false;
                }
                await _unitOfWork.SaveChangesAsync();
                return Json(new
                {
                    success = true,
                    isActive = category.IsActive,
                    message = category.IsActive ? "دسته‌بندی فعال شد." : "دسته‌بندی و زیردسته‌های حذف‌نشده آن غیرفعال شدند."
                });
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Delete(int id, int? newParentId = null, bool moveToRoot = false)
        {
            if (!ModelState.IsValid || id <= 0 || (newParentId.HasValue && newParentId.Value <= 0))
                return Failure("شناسه دسته‌بندی یا مقصد انتقال معتبر نیست.");
            if (moveToRoot && newParentId.HasValue)
                return Failure("انتقال به ریشه و انتخاب والد جدید نباید هم‌زمان انجام شوند.");

            return await ExecuteMutationAsync(nameof(Delete), async () =>
            {
                var categories = await ReadHierarchyAsync(tracking: true);
                var lookup = categories.ToDictionary(c => c.Id);
                if (!lookup.TryGetValue(id, out var category) || category.IsDeleted)
                    return Failure("دسته‌بندی یافت نشد یا قبلاً به زباله‌دان منتقل شده است.");

                // Preserve the existing conservative rule, including soft-deleted products.
                if (await _context.Products.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == id))
                    return Failure("این دسته‌بندی دارای محصول (حتی در زباله‌دان) است. ابتدا ارتباط محصولات را تعیین تکلیف کنید.");

                if (!TryGetSubtree(categories, id, out _))
                    return Failure("ساختار زیرشاخه دارای رابطه حلقه‌ای است و باید اصلاح شود.");
                var children = categories.Where(c => !c.IsDeleted && c.ParentCategoryId == id).ToList();
                if (children.Count > 0)
                {
                    if (!moveToRoot && !newParentId.HasValue)
                        return Failure("این دسته‌بندی دارای زیردسته است. مقصد انتقال را انتخاب کنید.", true);
                    int? destination = moveToRoot ? null : newParentId;
                    if (!IsValidParent(lookup, id, destination, requireActive: true))
                        return Failure("مقصد انتقال معتبر نیست یا در زیرشاخه دسته‌بندی قرار دارد.");
                    // Validate all moves before changing any tracked entity.
                    // Existing names at destination (including trash) remain reserved.
                    var movingIds = children.Select(c => c.Id).ToList();
                    foreach (var child in children)
                    {
                        string childName = CategoryName(child).Trim();
                        if (string.IsNullOrWhiteSpace(childName))
                            return Failure("نام یکی از زیردسته‌ها معتبر نیست؛ ابتدا آن را اصلاح کنید.");
                        if (await NameExistsAsync(childName, destination, child.Id, movingIds))
                            return Failure("انتقال زیردسته‌ها موجب تداخل نام در مقصد می‌شود. مقصد دیگری انتخاب کنید.");
                    }
                    foreach (var child in children) child.ParentCategoryId = destination;
                }
                else if (newParentId.HasValue || moveToRoot)
                {
                    return Failure("این دسته‌بندی دیگر زیردسته‌ای برای انتقال ندارد. فهرست را به‌روزرسانی کنید.");
                }

                // Preserve Repository soft-delete/audit convention. Deleted children keep their old parent.
                category.IsActive = false;
                _unitOfWork.Repository<Category>().Delete(category);
                await _unitOfWork.SaveChangesAsync();
                return Json(new
                {
                    success = true,
                    message = children.Count > 0
                        ? "دسته‌بندی به زباله‌دان منتقل شد و زیردسته‌ها به مقصد انتخاب‌شده انتقال یافتند."
                        : "دسته‌بندی با موفقیت به زباله‌دان منتقل شد."
                });
            });
        }

        // Preserve the existing standalone Trash route and view.
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> Trash()
        {
            var deletedCategories = await _context.Categories.IgnoreQueryFilters().AsNoTracking()
                .Include(c => c.ParentCategory).Where(c => c.IsDeleted)
                .OrderBy(c => c.Name).ThenBy(c => c.Id).ToListAsync();
            return View(deletedCategories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> Restore(int id, int? newParentId = null, bool moveToRoot = false)
        {
            if (!ModelState.IsValid || id <= 0 || (newParentId.HasValue && newParentId.Value <= 0))
                return Failure("شناسه دسته‌بندی یا والد معتبر نیست.");
            if (moveToRoot && newParentId.HasValue)
                return Failure("انتقال به ریشه و انتخاب والد جدید نباید هم‌زمان انجام شوند.");

            return await ExecuteMutationAsync(nameof(Restore), async () =>
            {
                var categories = await ReadHierarchyAsync(tracking: true);
                var lookup = categories.ToDictionary(c => c.Id);
                if (!lookup.TryGetValue(id, out var category) || !category.IsDeleted)
                    return Failure("دسته‌بندی موردنظر در زباله‌دان یافت نشد.");
                int? destination = moveToRoot ? null : (newParentId ?? category.ParentCategoryId);
                if (!IsValidParent(lookup, id, destination, requireActive: true))
                    return Failure("والد قبلی یا مقصد انتخاب‌شده معتبر و فعال نیست. والد جدید یا ریشه را انتخاب کنید.", true);

                string name = CategoryName(category).Trim();
                string slug = (category.Slug ?? string.Empty).Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(slug))
                    return Failure("نام یا لینک دسته‌بندی حذف‌شده معتبر نیست و نیاز به اصلاح اطلاعات دارد.");
                if (await SlugExistsAsync(slug, id))
                    return Failure("لینک این دسته‌بندی با رکورد دیگری تداخل دارد و بازیابی امکان‌پذیر نیست.");
                if (await NameExistsAsync(name, destination, id))
                    return Failure("دسته‌بندی دیگری با همین نام در شاخه مقصد یا زباله‌دان وجود دارد.", true);
                if (!TryGetSubtree(categories, id, out var subtree, ignoreIncomingRootEdge: destination != category.ParentCategoryId))
                    return Failure("ساختار زیرشاخه دارای رابطه حلقه‌ای است و باید اصلاح شود.");
                // Legacy inconsistent records cannot be restored as inactive with active products/descendants.
                if (subtree.Any(c => c.Id != id && !c.IsDeleted && c.IsActive) ||
                    await HasActiveProductsAsync(subtree, includeRootId: id))
                    return Failure("ابتدا محصولات یا زیردسته‌های فعال مرتبط با این دسته‌بندی را تعیین تکلیف کنید.");

                category.ParentCategoryId = destination;
                category.IsDeleted = false;
                category.IsActive = false;
                category.DeletedAt = null;
                // Preserve historical name/slug during restoration, without silently renaming the record.
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, isActive = false, message = "دسته‌بندی با موفقیت بازیابی شد و در وضعیت غیرفعال قرار گرفت." });
            });
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.View)]
        public async Task<IActionResult> GetDeletedCategories()
        {
            try
            {
                var categories = await ReadHierarchyAsync();
                var lookup = categories.ToDictionary(c => c.Id);
                return Json(categories.Where(c => c.IsDeleted).OrderBy(CategoryName).ThenBy(c => c.Id)
                    .Select(c => new
                    {
                        id = c.Id,
                        title = CategoryName(c),
                        parentTitle = c.ParentCategoryId.HasValue && lookup.TryGetValue(c.ParentCategoryId.Value, out var parent)
                            ? CategoryName(parent) : "---"
                    }).ToList());
            }
            catch (Exception ex)
            {
                LogError(nameof(GetDeletedCategories), ex);
                return StatusCode(500, new { message = "خطا در دریافت اطلاعات زباله‌دان." });
            }
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.Delete)]
        public async Task<IActionResult> GetCategoriesForTransfer(int excludeId)
        {
            if (!ModelState.IsValid || excludeId <= 0) return BadRequest(new { message = "شناسه دسته‌بندی معتبر نیست." });
            try
            {
                var categories = await ReadHierarchyAsync();
                var lookup = categories.ToDictionary(c => c.Id);
                if (!lookup.ContainsKey(excludeId)) return NotFound(new { message = "دسته‌بندی یافت نشد." });
                var valid = categories.Where(c => IsValidParent(lookup, excludeId, c.Id, true))
                    .Select(c => new { id = c.Id, name = CategoryPath(lookup, c.Id) })
                    .OrderBy(c => c.name).ThenBy(c => c.id).ToList();
                return Json(valid);
            }
            catch (Exception ex)
            {
                LogError(nameof(GetCategoriesForTransfer), ex);
                return StatusCode(500, new { message = "خطا در دریافت مقصدهای انتقال." });
            }
        }

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Categories.GetDeletedCount)]
        public async Task<IActionResult> GetDeletedCount()
        {
            var count = await _context.Categories.IgnoreQueryFilters().CountAsync(c => c.IsDeleted);
            return Json(new { count });
        }

        // ------------------------------------------
        // Local helpers (no new service or migration)
        // ------------------------------------------
        private JsonResult Failure(string message, bool requiresNewParent = false)
            => Json(new { success = false, message, requiresNewParent });

        private static void LogError(string operation, Exception ex)
            => System.Diagnostics.Trace.TraceError("Category {0} failed: {1}", operation, ex);

        private async Task<IActionResult> ExecuteMutationAsync(string operation, Func<Task<IActionResult>> action)
        {
            try { return await action(); }
            catch (DbUpdateConcurrencyException ex)
            {
                LogError(operation, ex);
                return Failure("اطلاعات توسط کاربر دیگری تغییر کرده است. فهرست را به‌روزرسانی کنید.");
            }
            catch (DbUpdateException ex)
            {
                LogError(operation, ex);
                return Failure("ذخیره اطلاعات امکان‌پذیر نبود. عنوان، لینک و ارتباطات دسته‌بندی را بررسی کنید.");
            }
            catch (Exception ex)
            {
                LogError(operation, ex);
                return Failure("خطایی هنگام انجام عملیات رخ داد. وضعیت اطلاعات را بررسی کنید.");
            }
        }

        private bool TryNormalizeModel(CategoryFormViewModel model, bool isCreate,
            out string name, out string slug, out string error)
        {
            name = model?.Name?.Trim() ?? string.Empty;
            slug = model?.Slug?.Trim().ToLowerInvariant() ?? string.Empty;
            error = "اطلاعات واردشده نامعتبر است. لطفاً فرم را بررسی کنید.";
            if (model == null || !ModelState.IsValid || (isCreate ? model.Id != 0 : model.Id <= 0) ||
                (model.ParentCategoryId.HasValue && model.ParentCategoryId.Value <= 0)) return false;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                error = "نام دسته‌بندی باید بین ۱ تا ۱۰۰ کاراکتر باشد.";
                return false;
            }
            if (slug.Length > 100 || !Regex.IsMatch(slug, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"))
            {
                error = "لینک دسته‌بندی باید حداکثر ۱۰۰ کاراکتر و شامل حروف انگلیسی، اعداد و خط تیره میان بخش‌ها باشد.";
                return false;
            }
            return true;
        }

        private Task<List<Category>> ReadHierarchyAsync(bool tracking = false)
        {
            var query = _context.Categories.IgnoreQueryFilters();
            return (tracking ? query.AsTracking() : query.AsNoTracking()).ToListAsync();
        }

        private static string CategoryName(Category c)
            => string.IsNullOrWhiteSpace(c.Name) ? (c.Title ?? string.Empty) : c.Name;

        private Task<bool> SlugExistsAsync(string slug, int excludeId)
            => _context.Categories.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(c => c.Id != excludeId && c.Slug.Trim().ToLower() == slug);

#nullable enable annotations
        private Task<bool> NameExistsAsync(string name, int? parentId, int excludeId, List<int>? movingIds = null)
#nullable restore annotations
        {
            var query = _context.Categories.IgnoreQueryFilters().AsNoTracking().Where(c => c.Id != excludeId);
            if (movingIds != null && movingIds.Count > 0)
                query = query.Where(c => c.ParentCategoryId == parentId || movingIds.Contains(c.Id));
            else
                query = query.Where(c => c.ParentCategoryId == parentId);
            return query.AnyAsync(c => c.Name.Trim() == name ||
                ((c.Name == null || c.Name.Trim() == "") && c.Title.Trim() == name));
        }

        private async Task<bool> HasActiveProductsAsync(IEnumerable<Category> subtree, int? includeRootId = null)
        {
            var ids = subtree.Where(c => !c.IsDeleted || c.Id == includeRootId).Select(c => c.Id).Distinct().ToList();
            if (ids.Count == 0) return false;
            return await _context.Products.IgnoreQueryFilters()
                .AnyAsync(p => ids.Contains(p.CategoryId) && !p.IsDeleted && p.IsActive);
        }

        private static bool IsValidParent(IReadOnlyDictionary<int, Category> lookup, int? categoryId,
            int? parentId, bool requireActive)
        {
            var visited = new HashSet<int>();
            while (parentId.HasValue)
            {
                int id = parentId.Value;
                if (id <= 0 || id == categoryId || !visited.Add(id) || !lookup.TryGetValue(id, out var parent)) return false;
                if (parent.IsDeleted || (requireActive && !parent.IsActive)) return false;
                parentId = parent.ParentCategoryId;
            }
            return true;
        }

        private static bool TryGetSubtree(IEnumerable<Category> categories, int rootId, out List<Category> subtree,
            bool ignoreIncomingRootEdge = false)
        {
            subtree = new List<Category>();
            var lookup = categories.ToDictionary(c => c.Id);
            if (!lookup.TryGetValue(rootId, out var root)) return false;
            var byParent = lookup.Values.Where(c => c.ParentCategoryId.HasValue && (!ignoreIncomingRootEdge || c.Id != rootId))
                .ToLookup(c => c.ParentCategoryId!.Value);
            var stack = new Stack<Category>();
            var visited = new HashSet<int>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var item = stack.Pop();
                if (!visited.Add(item.Id)) return false;
                subtree.Add(item);
                // Traverse even inactive/deleted intermediates; only live entities are changed.
                foreach (var child in byParent[item.Id]) stack.Push(child);
            }
            return true;
        }

        private List<CategoryListViewModel> FlattenCategories(IEnumerable<Category> all)
        {
            var live = all.Where(c => !c.IsDeleted).OrderBy(c => c.DisplayOrder).ThenBy(CategoryName).ThenBy(c => c.Id).ToList();
            var lookup = live.ToDictionary(c => c.Id);
            var children = live.Where(c => c.ParentCategoryId.HasValue).ToLookup(c => c.ParentCategoryId!.Value);
            var result = new List<CategoryListViewModel>();
            var visited = new HashSet<int>();
            var stack = new Stack<(Category Item, int Depth, int RootId, string RootName)>();
            foreach (var root in live.Where(c => !c.ParentCategoryId.HasValue).Reverse())
                stack.Push((root, 0, root.Id, CategoryName(root)));

            CategoryListViewModel Map(Category item, int depth, int rootId, string rootName)
            {
                var model = _mapper.Map<CategoryListViewModel>(item);
                model.Id = item.Id;
                model.Name = CategoryName(item);
                model.Slug = item.Slug ?? string.Empty;
                model.IsActive = item.IsActive;
                model.Depth = depth;
                model.RootCategoryId = rootId;
                model.RootCategoryName = rootName;
                model.ParentCategoryName = item.ParentCategoryId.HasValue && lookup.TryGetValue(item.ParentCategoryId.Value, out var parent)
                    ? CategoryName(parent) : string.Empty;
                model.HasChildren = children[item.Id].Any();
                return model;
            }

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (!visited.Add(node.Item.Id)) continue;
                result.Add(Map(node.Item, node.Depth, node.RootId, node.RootName));
                foreach (var child in children[node.Item.Id].Reverse())
                    stack.Push((child, node.Depth + 1, node.RootId, node.RootName));
            }
            // Legacy orphans/cycles remain visible for repair, not silently hidden.
            foreach (var item in live.Where(c => !visited.Contains(c.Id)))
                result.Add(Map(item, 0, 0, string.Empty));
            return result;
        }

        private static string CategoryPath(IReadOnlyDictionary<int, Category> lookup, int id)
        {
            var names = new Stack<string>();
            var visited = new HashSet<int>();
            int? current = id;
            while (current.HasValue && visited.Add(current.Value) && lookup.TryGetValue(current.Value, out var item))
            {
                names.Push(CategoryName(item));
                current = item.ParentCategoryId;
            }
            return string.Join(" / ", names);
        }

        private async Task<List<SelectListItem>> GetCategorySelectListAsync(int? excludeId = null, int? currentParentId = null)
        {
            var categories = await ReadHierarchyAsync();
            var lookup = categories.ToDictionary(c => c.Id);
            var items = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "--- دسته اصلی (بدون والد) ---" }
            };
            items.AddRange(categories.Where(c => IsValidParent(lookup, excludeId, c.Id, true))
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = CategoryPath(lookup, c.Id) })
                .OrderBy(c => c.Text).ThenBy(c => c.Value));
            // Preserve an existing inactive/invalid parent visibly instead of silently selecting root.
            if (currentParentId.HasValue && !items.Any(i => i.Value == currentParentId.Value.ToString()))
            {
                string currentName = lookup.TryGetValue(currentParentId.Value, out var currentParent)
                    ? CategoryName(currentParent) : $"شناسه {currentParentId.Value}";
                items.Add(new SelectListItem
                {
                    Value = currentParentId.Value.ToString(),
                    Text = $"{currentName} (والد فعلی؛ غیرفعال یا نامعتبر)"
                });
            }
            return items;
        }
    }
}
