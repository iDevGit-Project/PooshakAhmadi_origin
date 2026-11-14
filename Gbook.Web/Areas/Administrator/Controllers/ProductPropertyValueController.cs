using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Area("Administrator")]
[Authorize]
public class ProductPropertyValueController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductPropertyValueController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.ProductPropertyValue.View)]
    public async Task<IActionResult> ProductProperty(int id)
    {
        try
        {
            var product = await _unitOfWork.Repository<Product>().GetAsync(
                filter: p => p.Id == id,
                includeProperties: "ProductFeatures" // دقت کنید که نام Navigation Property در کلاس کالا دقیقا همین باشد
            );

            if (product == null) return NotFound();

            // پر کردن ViewModel همراه با کنترل Null بودن ویژگی‌ها
            var viewModel = new ProductFeaturesViewModel
            {
                ProductId = product.Id,
                ProductTitle = product.Title ?? "بدون نام",

                // فیلتر کردن ویژگی‌های حذف شده و ارسال آن‌ها به همراه IsActive
                // اگر ProductFeatures نال بود، یک لیست خالی برمی‌گرداند تا Select ارور ندهد
                Features = product.ProductFeatures?
                    .Where(f => !f.IsDeleted) // جلوگیری از نمایش رکوردهای حذف منطقی شده
                    .OrderByDescending(f => f.Id) // مرتب‌سازی برای نمایش بهتر در جدول
                    .Select(f => new FeatureItemDto
                    {
                        Id = f.Id,
                        Title = f.Title,
                        Value = f.Value,
                        IsActive = f.IsActive // ارسال وضعیت برای تغییر Badge در View
                    }).ToList() ?? new List<FeatureItemDto>()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            // با این کار اگر خطای دیگری (مثل پیدا نکردن View یا اشتباه بودن اسم include) رخ دهد، 
            // متن دقیق خطا روی صفحه چاپ می‌شود تا متوجه علت آن شوید
            return Content($"متن دقیق خطای سرور: {ex.Message} | StackTrace: {ex.StackTrace}");
        }
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ProductPropertyValue.AddProperty)]
    public async Task<IActionResult> AddProperty(int productId, string title, string value)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(value))
            return Json(new { success = false, message = "عنوان و مقدار ویژگی الزامی است." });

        // نرمال‌سازی عنوان برای مقایسه دقیق‌تر (حذف فاصله و دو نقطه)
        string normalizedTitle = title.Replace(":", "").Trim().ToLower();

        // بررسی وجود رکورد تکراری با استفاده از متد GetAsync موجود در IGenericRepository
        var existingFeature = await _unitOfWork.Repository<ProductFeature>().GetAsync(
            filter: f => f.ProductId == productId
                      && f.Title.Replace(":", "").Trim().ToLower() == normalizedTitle
                      && f.IsDeleted == false
        );

        // اگر existingFeature مقدار null نداشته باشد، یعنی رکورد تکراری است
        if (existingFeature != null)
        {
            return Json(new { success = false, message = "این ویژگی قبلاً برای این محصول ثبت شده است." });
        }

        var newFeature = new ProductFeature
        {
            ProductId = productId,
            Title = title.Trim(),
            Value = value.Trim(),
            DisplayOrder = 0, // در صورت نیاز به پیاده‌سازی مرتب‌سازی در آینده
            IsActive = true   // ثبت ویژگی جدید به صورت فعال
        };

        await _unitOfWork.Repository<ProductFeature>().AddAsync(newFeature);
        await _unitOfWork.SaveChangesAsync();

        return Json(new { success = true, message = "ویژگی با موفقیت ثبت شد.", id = newFeature.Id });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ProductPropertyValue.DeleteProperty)]
    public async Task<IActionResult> DeleteProperty(int id)
    {
        try
        {
            // دریافت رکورد
            var property = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
            if (property == null || property.IsDeleted)
            {
                return Json(new { success = false, message = "ویژگی مورد نظر یافت نشد یا قبلاً حذف شده است." });
            }

            // اعمال حذف منطقی
            property.IsDeleted = true;

            _unitOfWork.Repository<ProductFeature>().Update(property);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "ویژگی با موفقیت حذف شد." });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "در عملیات حذف خطایی رخ داد." });
        }
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ProductPropertyValue.ChangeStatusProperty)]
    public async Task<IActionResult> ChangeStatusProperty(int id)
    {
        try
        {
            // دریافت رکورد
            var property = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
            if (property == null || property.IsDeleted)
            {
                return Json(new { success = false, message = "ویژگی مورد نظر یافت نشد." });
            }

            // تغییر وضعیت (Toggle)
            property.IsActive = !property.IsActive;

            _unitOfWork.Repository<ProductFeature>().Update(property);
            await _unitOfWork.SaveChangesAsync();

            string statusMessage = property.IsActive ? "فعال" : "غیرفعال";
            return Json(new { success = true, message = $"وضعیت ویژگی با موفقیت {statusMessage} شد.", isActive = property.IsActive });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "در تغییر وضعیت خطایی رخ داد." });
        }
    }

    [HttpPost]
    [Authorize(Policy = Permissions.ProductPropertyValue.EditProperty)]
    public async Task<IActionResult> EditProperty(int id, string title, string value)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(value))
                return Json(new { success = false, message = "عنوان و مقدار ویژگی الزامی است." });

            var feature = await _unitOfWork.Repository<ProductFeature>().GetByIdAsync(id);
            if (feature == null)
                return Json(new { success = false, message = "ویژگی مورد نظر یافت نشد." });

            feature.Title = title.Trim();
            feature.Value = value.Trim();

            // در اکثر پیاده‌سازی‌های UOW اگر موجودیت Track شده باشد نیازی به Update صریح نیست،
            // اما برای اطمینان و رعایت الگوی استاندارد متد Update را فراخوانی می‌کنیم
            _unitOfWork.Repository<ProductFeature>().Update(feature);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "ویژگی با موفقیت ویرایش شد." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "خطا در ویرایش: " + ex.Message });
        }
    }

}

