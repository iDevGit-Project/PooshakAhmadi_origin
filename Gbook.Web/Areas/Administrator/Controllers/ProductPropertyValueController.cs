using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class ProductPropertyValueController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductPropertyValueController> _logger;

        public ProductPropertyValueController(IUnitOfWork unitOfWork, ILogger<ProductPropertyValueController> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.ProductPropertyValue.View)]
        public async Task<IActionResult> ProductProperty(int id)
        {
            if (id <= 0) return NotFound();
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetAsync(
                    filter: p => p.Id == id && !p.IsDeleted, includeProperties: "ProductFeatures");
                if (product == null) return NotFound();
                return View(new ProductFeaturesViewModel
                {
                    ProductId = product.Id,
                    ProductTitle = product.Title,
                    Features = (product.ProductFeatures ?? new List<ProductFeature>())
                        .Where(f => !f.IsDeleted).OrderByDescending(f => f.Id)
                        .Select(f => new FeatureItemDto { Id = f.Id, Title = f.Title, Value = f.Value, IsActive = f.IsActive }).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading product features for product {ProductId}", id);
                TempData["ErrorMessage"] = "در بارگذاری ویژگی‌های محصول خطایی رخ داد.";
                return RedirectToAction("Index", "Product", new { area = "Administrator" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.AddProperty)]
        public async Task<IActionResult> AddProperty(int productId, string title, string value)
        {
            if (!ModelState.IsValid || productId <= 0) return Failure("اطلاعات درخواست معتبر نیست.");
            title = (title ?? string.Empty).Trim();
            value = (value ?? string.Empty).Trim();
            var error = ValidateFeature(title, value);
            if (error != null) return Failure(error);
            try
            {
                if (!await ProductExistsAsync(productId)) return Failure("محصول موردنظر یافت نشد.");
                var features = await _unitOfWork.Repository<ProductFeature>().GetAllAsync(
                    filter: f => f.ProductId == productId && !f.IsDeleted);
                var normalizedTitle = NormalizeFeatureTitle(title);
                if (features.Any(f => NormalizeFeatureTitle(f.Title) == normalizedTitle))
                    return Failure("این عنوان ویژگی قبلاً برای محصول ثبت شده است.");
                var newFeature = new ProductFeature
                {
                    ProductId = productId,
                    Title = title,
                    Value = value,
                    DisplayOrder = 0,
                    IsActive = true,
                    IsDeleted = false
                };
                await _unitOfWork.Repository<ProductFeature>().AddAsync(newFeature);
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = "ویژگی با موفقیت ثبت شد.", id = newFeature.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding feature for product {ProductId}", productId);
                return Failure("در ثبت ویژگی خطایی رخ داد.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.DeleteProperty)]
        public async Task<IActionResult> DeleteProperty(int id)
        {
            if (!ModelState.IsValid || id <= 0) return Failure("شناسه ویژگی معتبر نیست.");
            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted) return Failure("ویژگی موردنظر یافت نشد یا قبلاً حذف شده است.");
                if (!await ProductExistsAsync(feature.ProductId)) return Failure("محصول مرتبط معتبر نیست.");
                feature.IsDeleted = true;
                feature.IsActive = false;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = "ویژگی با موفقیت به‌صورت منطقی حذف شد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product feature {FeatureId}", id);
                return Failure("در حذف ویژگی خطایی رخ داد.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.ChangeStatusProperty)]
        public async Task<IActionResult> ChangeStatusProperty(int id)
        {
            if (!ModelState.IsValid || id <= 0) return Failure("شناسه ویژگی معتبر نیست.");
            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted) return Failure("ویژگی موردنظر یافت نشد.");
                if (!await ProductExistsAsync(feature.ProductId)) return Failure("محصول مرتبط معتبر نیست.");
                feature.IsActive = !feature.IsActive;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = feature.IsActive ? "ویژگی فعال شد." : "ویژگی غیرفعال شد.", isActive = feature.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling product feature {FeatureId}", id);
                return Failure("در تغییر وضعیت ویژگی خطایی رخ داد.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.EditProperty)]
        public async Task<IActionResult> EditProperty(int id, string title, string value)
        {
            if (!ModelState.IsValid || id <= 0) return Failure("اطلاعات درخواست معتبر نیست.");
            title = (title ?? string.Empty).Trim();
            value = (value ?? string.Empty).Trim();
            var error = ValidateFeature(title, value);
            if (error != null) return Failure(error);
            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted) return Failure("ویژگی موردنظر یافت نشد.");
                if (!await ProductExistsAsync(feature.ProductId)) return Failure("محصول مرتبط معتبر نیست.");
                var others = await _unitOfWork.Repository<ProductFeature>().GetAllAsync(
                    filter: f => f.ProductId == feature.ProductId && f.Id != id && !f.IsDeleted);
                var normalizedTitle = NormalizeFeatureTitle(title);
                if (others.Any(f => NormalizeFeatureTitle(f.Title) == normalizedTitle))
                    return Failure("عنوان انتخاب‌شده برای ویژگی دیگری ثبت شده است.");
                feature.Title = title;
                feature.Value = value;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = "ویژگی با موفقیت ویرایش شد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing product feature {FeatureId}", id);
                return Failure("در ویرایش ویژگی خطایی رخ داد.");
            }
        }

        private async Task<bool> ProductExistsAsync(int productId)
        {
            return await _unitOfWork.Repository<Product>().GetAsync(
                filter: p => p.Id == productId && !p.IsDeleted) != null;
        }

        private JsonResult Failure(string message) => Json(new { success = false, message });

#nullable enable annotations
        private static string? ValidateFeature(string title, string value)
#nullable restore annotations
        {
            if (string.IsNullOrWhiteSpace(NormalizeFeatureTitle(title)) || string.IsNullOrWhiteSpace(value))
                return "عنوان و مقدار ویژگی الزامی هستند.";
            if (title.Length > 150) return "عنوان ویژگی نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.";
            if (value.Length > 500) return "مقدار ویژگی نمی‌تواند بیشتر از ۵۰۰ کاراکتر باشد.";
            return null;
        }

#nullable enable annotations
        private static string NormalizeFeatureTitle(string? title)
#nullable restore annotations
        {
            var normalized = (title ?? string.Empty).Replace(":", string.Empty).Replace("：", string.Empty)
                .Replace("ي", "ی").Replace("ك", "ک");
            return Regex.Replace(normalized, @"\s+", " ").Trim().ToUpperInvariant();
        }
    }
}

