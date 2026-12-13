<div dir="rtl" lang="fa">

# معماری فنی و ساختار راهکار

## ساختار راهکار و وابستگی‌های مستقیم

در ۲۲ آذر ۱۴۰۵ فرمان `dotnet --version` در ریشهٔ مخزن مقدار `10.0.402` را برگرداند. هر چهار پروژهٔ راهکار `PooshakAhmadi.sln` چارچوب `net8.0` را هدف می‌گیرند. نسخهٔ ابزار ساخت و چارچوب هدف دو مشخصهٔ مستقل‌اند.

| لایه | مسیر فایل پروژه | ارجاع مستقیم به پروژه‌ها |
|---|---|---|
| دامنه | `Gbook.Domain/PooshakAhmadi.Domain.csproj` | ندارد |
| کاربرد | `Gbook.Application/PooshakAhmadi.Application.csproj` | دامنه |
| زیرساخت | `Gbook.Infrastructure/PooshakAhmadi.Infrastructure.csproj` | کاربرد و دامنه |
| وب | `Gbook.Web/PooshakAhmadi.Web.csproj` | دامنه و زیرساخت |

## اجزای معماری

رابط وب از ASP.NET Core MVC و Razor استفاده می‌کند. احراز هویت با Identity و JWT و دسترسی به SQL Server با EF Core پیاده‌سازی شده است. نسخهٔ `8.0.20` در اسکریپت تاریخی [S05] آمده است.

| لایه | اجزای مشاهده‌شده | قرارداد |
|---|---|---|
| Domain | `Gbook.Domain.Entities`, `PooshakAhmadi.Domain.Entities`, `Gbook.Domain.Context.ApplicationDbContext`, BaseEntity، `IdentityUser<int>` و `IdentityRole<int>` | موجودیت، EF mapping و کلیدها؛ شکل فعلی را حفظ کن |
| Application | `Gbook.Application.Interfaces.Services`, DTO، `IAuthService`, `IProfileService`, `ICentralInventoryService`, `IShoppingCartService`, `ICartCheckoutPreviewService`, `IOrderService`, `IInventoryBasedPricingEngine`, `ISalesChannelPricingService` | قراردادهای موجود؛ AuthService در namespace Application است؛ وابستگی مستقیم به Permissions لایه Infrastructure سبب خطای Build شد |
| Infrastructure | `PooshakAhmadi.Infrastructure.Inventory`, `PooshakAhmadi.Infrastructure.Orders`, `Gbook.Infrastructure.DbTools`, `.Security`, `.Services`, Repository/UoW، FileService، SMS | پیاده‌سازی سرویس‌ها، سیاست‌ها، Seed؛ DI scoped برای DbContext و سرویس‌ها |
| Web | `Gbook.Web.Areas.Administrator.Controllers` و `PooshakAhmadi.Web.Areas.Administrator.Controllers`، Razor ViewModel، JS/CSS، Middleware، Program.cs | Area Administrator، StoreFront؛ مسیر فیزیکی دقیق از Git |

## کاتالوگ و رابط
- CategoryController، ProductController، ProductGalleryController، ProductPropertyValueController، ProductVariantManagementController، Brand controller (سورس بسته نهایی برند در دسترس قطعی نیست)، SliderController، RoleController، UserManagementController، AccountController؛ مسیر SiteSettings و Dashboard باید از repo پیدا شود.
- ProductFormViewModel: Id، Title، Slug، ShortDescription، Price، DiscountedPrice، CategoryId، BrandId، Description، TableOfContents، ImageFile، CurrentImageUrl، IsDigital (نمایش فقط خواندنی در Edit). ثبت پایه با Stock=0 و IsActive=false؛ نوع محصول بعد از ثبت تغییر نمی‌کند. قیمت/موجودی تنوع مستقل؛ از فرم پایه موجودی تغییر نکند.
- `Areas/Administrator/Views/Product/Edit.cshtml`، `productForm`، `realFileInput`، `customFileDisplay`، `customFileBtn`، `AdminProductEditScripts` حفظ شوند. CKEditor برای Description/TableOfContents، Select2 برای دسته/برند، SweetAlert2/Toastr برای اعلان‌ها، jQuery validation. Loader مشترک فقط عملیات ذخیره، نه انتخاب فایل. `wwwroot/admin/js/js_category/category-ajax.js`، Category Index و partialهای Create/Edit در ZIP B.2.
- Ecomus: فایل‌های HTML فارسی‌سازی شده با ShopTheme، `_ShopReferencesCSS`، topbar/header، slider، marquee، دسته‌ها، mobile menu/offcanvas، mini-cart و footer. وجود صفحات wishlist/account/blog/checkout در قالب اثبات پیاده‌سازی backend نیست. از داده placeholder، لینک html و برند قدیمی در Release جلوگیری کن. Metronic RTL برای پنل؛ `fa-IR` در Program، PersianDateTimeConvert ثبت شده.

## امنیت
- `AdminBaseController`: Area Administrator و Identity.Application. AccountController Login با نام کاربری/رمز؛ IsActive و عضویت Developer/SuperAdmin/Admin، `PasswordSignInAsync(... lockoutOnFailure:true)`؛ LoginWith2fa فعلاً NotFound؛ Logout POST/AntiForgery؛ ChangePassword با Identity و RefreshSignIn؛ RedirectToLocal. `UserManagementController`: GET `/Administrator/Users` و `Details/{id:int}` JSON؛ GET/POST ResetSuperAdminPassword فقط Developer؛ SuperAdmin حق دیدن Developer و سایر SuperAdminها ندارد. اکشن تخصیص نقش/غیرفعال‌سازی عمومی در فایل‌های دریافت‌شده نیست؛ ایجاد نکن تا ضرورت/وجود واقعی بررسی شود.
- RoleController فقط Developer؛ Create/Edit (فقط DisplayName)/Delete، UploadProfileImage، ManagePermissions GET/POST؛ نقش‌های Developer/SuperAdmin/Admin/Buyer/User غیرقابل حذف؛ نقش سفارشی دارای عضو غیرقابل حذف؛ Permissionهای Developer read-only، DeveloperOnly برای سایر نقش‌ها ممنوع.
- Permissions.cs: ۹ گروه، ۴۷ Permission (۳۸ عادی، ۹ DeveloperOnly): Categories ۶، Products ۱۲، Brands ۵، ProductGalleries ۵، ProductPropertyValue ۵، Roles ۵، Sliders ۵، DeveloperNotes ۲، DeveloperDatabaseManagement ۲. Reflection روی constant string و DisplayAttribute/DeveloperOnlyAttribute. SKU فعلاً از Products.Edit؛ تعریف Permission مستقل انبار/سفارش/تنظیمات در فایل مذکور دیده نشده، نه اثبات عدم حفاظت.
- مشکل پیش از B.5: PolicyProvider `RequireClaim` به PermissionRequirement متصل نبود؛ Handler Developer bypass بر اساس Claim، Factory تکرار Role/Permission. بسته B.5 اصلاح اتصال، runtime access، نشست، Claims، role transaction، profile upload و JWT را هدف گرفته و Build/URM تأیید شده؛ تست ابطال فوری/همزمانی/OTP کامل نشده. فایل AuthService FIX.01 جایگزین نسخه B5 است؛ Allowed registry وابستگی Infrastructure حذف شد، فقط ClaimType=Permission و nonempty/distinct در صدور JWT؛ فیلتر نهایی در Program/Handler باید بررسی شود.
- Program قبل از بسته: رمز ۱۲ کاراکتر، digit/upper/lower/symbol، lockout ۵ بار/۱۵ دقیقه؛ cookie `PooshakAhmadi.Auth` HttpOnly/Secure Always/SameSite Lax، Ticket ۷ روز sliding؛ JWT validation issuer/audience/signature/lifetime، clock skew صفر، access ۱۵ دقیقه. بسته B5 تنظیمات امنیتی را اصلاح کرده؛ وضعیت دقیق فعلی از ZIP و repo مقایسه شود. JWT session_version بر اساس hash SecurityStamp در AuthService FIX.01؛ OTP crypto RNG، نرخ‌محدودکننده، refresh rotation؛ عمومی Forgot/ResetPassword عمداً بسته؛ Admin refresh نیازمند ورود مجدد. اطلاعات محرمانه Configuration را ثبت نکن.
- در `DbInitializer` سامانه فقط هنگام ساخت نقش سیستمی به آن مجوز اولیه می‌دهد. نقش تازهٔ Developer همهٔ مجوزها و نقش‌های تازهٔ SuperAdmin و Admin مجوزهای عادی را می‌گیرند. برای Buyer و User مجوز اولیه‌ای تعریف نشده است. ساخت هر نقش و تخصیص مجوزهای اولیهٔ آن در یک تراکنش انجام می‌شود. اجرای مجدد به نقش موجود، حتی اگر هیچ مجوزی نداشته باشد، مجوزی نمی‌افزاید. کنترل حساب‌های اولیه و وضعیت پیش‌فرض خاموش Seed تغییر نکرده است.

## انبار و قیمت‌گذاری [S05,S06]
- CentralInventoryService partial؛ IncreaseStockAsync، DecreaseStockAsync، AdjustStockAsync، ExecuteBulkStockOperationAsync و ChangePriceAsync/bulk؛ ذخیره گردش، کنترل رزرو و actor/idempotency مطابق سورس؛ عملیات قیمت نباید Stock را تغییر دهد. منبع موجودی WarehouseInventory به ازای Warehouse/SKU؛ صرفاً روی inventory service کار کن.
- InventoryBasedPricingEngine: target AllProducts/Category/Brand/Product/Variant، scope EligibleWarehouses/SingleWarehouse؛ trigger RemainingQuantity، RemainingStockPercentage نسبت به BaselineStock، RemainingAttributeValues با لینک یکتای ویژگی هر SKU موجود. در سورس trigger از Stock فیزیکی استفاده می‌کند نه Available؛ تغییر این سیاست بدون توافق ممنوع. Ruleها بر اساس Priority سپس Id، بازه شروع/پایان، active، هزینه و موجودی؛ اولین Rule معتبر؛ AutomaticMarkdownCalculator؛ ApproveBelowCostAsync/RevokeBelowCostAsync با actor/fingerprint و SetSuppressionAsync؛ KeepUntilManagerRelease در replenishment. مقادیر کارفرما و خروجی واقعی به تست نیاز دارد.
- SalesChannelPricingService و WarehouseProductPrice / ProductPriceHistory: قیمت عمومی تنوع و قیمت اختصاصی کانال/انبار طبق scope؛ `AllowIndependentOnlinePrices=false` در Program ارسالی. SmartPricingOptions ManagerRoles Admin/SuperAdmin/Developer، background reconciliation=false، interval ۵ دقیقه، اندازهٔ صفحه ۱۰۰؛ InventoryReservationOptions duration ۱۵ دقیقه، background expiration=false، interval یک دقیقه، batch 100. Workerها ثبت شده‌اند اما فعال بودن گزینه‌ها/کارکرد واقعی باید بررسی شود. کارکرد رزرو بدون worker در جریان Checkout باید مشخص باشد.

## سبد و سفارش
`ShoppingCartService`, `CartCheckoutPreviewService`, `OrderService` ثبت DI؛ OrderService partial در سورس ۲۳ نوامبر شامل GetOrderByIdAsync/GetOrderByNumberAsync/GetCustomerOrdersAsync/GetOrdersAsync، Include OrderItems و AsNoTracking و فیلتر مالکیت CustomerId از احراز هویت (نه request). پیاده‌سازی کامل Create/transition/payment و UI در دسترس قطعی نیست؛ بررسی repo فقط هنگام ورود به StoreFront. هیچ endpoint یا DTO جدید از روی حدس نساز.

</div>
