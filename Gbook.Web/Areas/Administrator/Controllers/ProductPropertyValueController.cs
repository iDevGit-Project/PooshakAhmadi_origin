using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class ProductPropertyValueController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ProductPropertyValueController> _logger;

        public ProductPropertyValueController(
            IUnitOfWork unitOfWork,
            ILogger<ProductPropertyValueController> logger)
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
                    filter: p => p.Id == id && !p.IsDeleted,
                    includeProperties: "ProductFeatures");

                if (product == null) return NotFound();

                var viewModel = new ProductFeaturesViewModel
                {
                    ProductId = product.Id,
                    ProductTitle = product.Title,
                    Features = (product.ProductFeatures ?? new List<ProductFeature>())
                        .Where(f => !f.IsDeleted)
                        .OrderByDescending(f => f.Id)
                        .Select(f => new FeatureItemDto
                        {
                            Id = f.Id,
                            Title = f.Title,
                            Value = f.Value,
                            IsActive = f.IsActive
                        })
                        .ToList()
                };

                return View(viewModel);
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
            if (productId <= 0 || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(value))
                return Json(new { success = false, message = "محصول، عنوان و مقدار ویژگی الزامی هستند." });

            title = title.Trim();
            value = value.Trim();

            try
            {
                var product = await _unitOfWork.Repository<Product>().GetAsync(
                    filter: p => p.Id == productId && !p.IsDeleted);

                if (product == null)
                    return Json(new { success = false, message = "محصول موردنظر یافت نشد." });

                var features = await _unitOfWork.Repository<ProductFeature>().GetAllAsync(
                    filter: f => f.ProductId == productId && !f.IsDeleted);

                var normalizedTitle = NormalizeFeatureTitle(title);
                if (features.Any(f => NormalizeFeatureTitle(f.Title) == normalizedTitle))
                    return Json(new { success = false, message = "این عنوان ویژگی قبلاً برای محصول ثبت شده است." });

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
                return Json(new { success = false, message = "در ثبت ویژگی خطایی رخ داد." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.DeleteProperty)]
        public async Task<IActionResult> DeleteProperty(int id)
        {
            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted)
                    return Json(new { success = false, message = "ویژگی موردنظر یافت نشد یا قبلاً حذف شده است." });

                feature.IsDeleted = true;
                feature.IsActive = false;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "ویژگی با موفقیت به‌صورت منطقی حذف شد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product feature {FeatureId}", id);
                return Json(new { success = false, message = "در حذف ویژگی خطایی رخ داد." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.ChangeStatusProperty)]
        public async Task<IActionResult> ChangeStatusProperty(int id)
        {
            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted)
                    return Json(new { success = false, message = "ویژگی موردنظر یافت نشد." });

                feature.IsActive = !feature.IsActive;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = feature.IsActive ? "ویژگی فعال شد." : "ویژگی غیرفعال شد.",
                    isActive = feature.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling product feature {FeatureId}", id);
                return Json(new { success = false, message = "در تغییر وضعیت ویژگی خطایی رخ داد." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductPropertyValue.EditProperty)]
        public async Task<IActionResult> EditProperty(int id, string title, string value)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(value))
                return Json(new { success = false, message = "عنوان و مقدار ویژگی الزامی است." });

            title = title.Trim();
            value = value.Trim();

            try
            {
                var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
                if (feature == null || feature.IsDeleted)
                    return Json(new { success = false, message = "ویژگی موردنظر یافت نشد." });

                var product = await _unitOfWork.Repository<Product>().GetAsync(
                    filter: p => p.Id == feature.ProductId && !p.IsDeleted);
                if (product == null)
                    return Json(new { success = false, message = "محصول مرتبط معتبر نیست." });

                var others = await _unitOfWork.Repository<ProductFeature>().GetAllAsync(
                    filter: f => f.ProductId == feature.ProductId && f.Id != id && !f.IsDeleted);

                var normalizedTitle = NormalizeFeatureTitle(title);
                if (others.Any(f => NormalizeFeatureTitle(f.Title) == normalizedTitle))
                    return Json(new { success = false, message = "عنوان انتخاب‌شده برای ویژگی دیگری ثبت شده است." });

                feature.Title = title;
                feature.Value = value;
                _unitOfWork.Repository<ProductFeature>().Update(feature);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "ویژگی با موفقیت ویرایش شد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing product feature {FeatureId}", id);
                return Json(new { success = false, message = "در ویرایش ویژگی خطایی رخ داد." });
            }
        }

        private static string NormalizeFeatureTitle(string? title)
        {
            return (title ?? string.Empty)
                .Replace(":", string.Empty)
                .Replace("：", string.Empty)
                .Replace("ي", "ی")
                .Replace("ك", "ک")
                .Trim()
                .ToUpperInvariant();
        }
    }
}

