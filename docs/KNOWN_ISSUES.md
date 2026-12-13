<div dir="rtl" lang="fa">

# مشکلات شناخته‌شده و بدهی فنی

## موانع انتشار در ۲۲ آذر ۱۴۰۵

- **P0 — انتشار خارجی در وضعیت `Blocked`**. در نسخهٔ `6d460e8`، فایل `Gbook.Web/appsettings.json` در خطوط ۳ تا ۵ و ۹ و ۱۷ مقادیر حساس دارد. اعتبار آن‌ها آزموده نشده است. پیش از انتشار، مقادیر را از فایل قابل ثبت خارج کنید، سابقهٔ Git را بررسی کنید و دربارهٔ تعویض اعتبارنامه‌های در معرض افشا تصمیم بگیرید. هیچ مقداری را در گزارش درج نکنید.
- **P1 — بستهٔ انتشار**. در `Gbook.Web/wwwroot/Admin/assets` دو آرشیو `css/css.rar` و `plugins/custom/tinymce/tinymce.rar` قرار دارند. دسترسی مستقیم از وب بررسی نشده است. محتوای بستهٔ انتشار و ضرورت نگهداری این آرشیوها را بررسی کنید.
- **تغییرات محلی خارج از ثبت پنل**. در بازبینی Git، حذف‌های `PooshakAhmadi_Initial_Main.sql`، `PooshakAhmadi_Initial_Validation.rar` و `PooshakAhmadi_Master_Cleanup.sql` ثبت نشده بودند. تصمیم دربارهٔ حذف یا بازیابی آن‌ها مستقل است.

## وضعیت خطاها و بدهی فنی

| شناسه | مسئله | شدت/وضعیت | اقدام |
|---|---|---|---|
| PRD-FIX-01 | فراخوانی قدیمی `toggleDigitalSection` | Implemented but Not Verified | در فرم ویرایش فقط توضیح خط ۴۳۰ باقی است. نتیجهٔ مستقل کنسول ثبت نشده است. |
| PRD-FIX-02 | ۴۰۴ `/uploads/products/...webp` | P1؛ باز | وجود فایل، URL و static root؛ تصویر قدیمی بدون حذف رکورد؛ اصلاح فقط با شاهد |
| PRD-FIX-03 / DASH-FIX-01 | Avatar نسبی با prefix Administrator | P1؛ نتیجه رفع قطعی نیست | partial مشترک، root-relative/Url.Content؛ نام واقعی |
| PRD-FIX-04 | تأخیر پنجرهٔ انتخاب فایل | Confirmed and Completed | کاربر سرعت باز شدن و حفظ نام فایل پس از انصراف را تأیید کرد. |
| PRD-FIX-05 / DASH-FIX-02 | BrowserLink unload violation | P3؛ محیط توسعه | Disable Browser Link در VS در صورت نیاز؛ تضعیف security policy ممنوع |
| PPV | آزمون مقادیر ویژگی محصول | Confirmed and Completed | آزمون AT-C01 با ویژگی موقت و حذف منطقی انجام شد. |
| PVM-DB01 | unique default در DB | P2؛ فاز دوم | بررسی قیود روی DB test؛ بدون migration خودکار |
| PVM-E02 / PVM-S03 | نرمال‌سازی فارسی و SKU collation | P2 | حفظ قرارداد فعلی، بررسی بعدی |
| PVM-C07 | جزئیات کامل رزرو و موجودی در UI | P2 | تست خاص رزرو هنوز مستقل تأیید نشده |
| PVM-TD01/02/03 | Strongly typed ViewModel به جای ViewData؛ تفکیک permission SKU؛ حذف comment | P2 | به تعویق افتاده |
| QA-01..04 | concurrency، SQL constraints، reservation/assignment خاص، تاریخچه قیمت | P2/Unknown | SQL و Runtime مستقل نیازمند تست؛ پیام موفقیت اثبات رکورد نیست |
| UMG-S01..09 / RMG-S01..08 | نقش stale، pagination، rate limit، حساب ثابت، نشست، فایل، transaction، فرم ناقص، audit | B.5 UI تأیید؛ لبه‌ها نامشخص | ZIP را با repo تطبیق؛ تکرار ممیزی کامل ممنوع |
| PER-S03..08 / CPF-S01..03 | اتصال Handler، DeveloperOnly، unknown policy و claims | B.5 UI تأیید؛ regression مهم | کنترل direct URL در E؛ JWT allowlist در AuthService FIX.01 حذف و به runtime واگذار شد |
| AUTH-S01..06 / ACC-S01..07 | ابطال نشست، JWT، rate limit، MFA، تغییر رمز، enumeration | بخشی اصلاح گزارش‌شده؛ تست تخصصی باز | Cookie/JWT و تغییر رمز حساب واقعی آزمون نشده؛ Production gate |
| ATS-S01..16 | OTP، نقش SuperAdmin، logging، rotation، reset purpose، SMS | اصلاح B5 گزارش‌شده؛ API runtime مستقل باز | تست API هنگام StoreFront؛ مسیر عمومی recovery موقتاً بسته؛ 2FA پنل غیرفعال |
| PRF-S01..03 | مالکیت پروفایل، EmailConfirmed و validation | نامشخص | caller و DTO واقعی؛ فقط هنگام کار مرتبط |
| SEED-S01..05 | Seed مجدد grants، legacy claims، config حساب، atomic bootstrap، MFA | عملیاتی/P2 | Seed off؛ هیچ اجرای مجدد برای دمو |
| JWT refresh | تمدید مدیریتی در FIX.01 رد می‌شود، session_version، token plaintext | تغییر عمدی بسته؛ API client سازگاری نامشخص | دمو مدیر Cookie؛ تست StoreFront؛ hash/family/replay فاز دوم |
| UI naming | نام تجاری و برچسب‌های پنل | Confirmed and Completed | DEMO-07 در `6d460e8` ثبت شد. مقصد پیوندهای نمونهٔ پابرگ جداگانه بررسی شود. |
| Pricing decimal | log تاریخی خطای Decimal برای 9999999999999999.99 | Unknown وضعیت جاری | تست culture و decimal روی مسیر مرتبط؛ قیمت SKU دو اعشار قبلاً تأیید |
| SQL backup | بازیابی در محیط جداگانه | P2 — Planned | کنترل فایل پشتیبان انجام شده است. آزمون بازیابی و ممیزی تخصصی باقی است. |
| Business rules | اعداد و ترکیب پک، عمده، شرایط تخفیف، ارسال و درگاه | Unknown؛ P0 برای جریان خرید | استخراج از قرارداد/سورس؛ از نمونه‌ها استفاده نشود |

بسته B.5 رفتار profile upload را با AntiForgery یا کنترل Same-Origin گزارش کرده است؛ این تصمیم جایگزین تضمین CSRF کامل نیست. پیش از Production اعتبارسنجی واقعی و endpointهای فعال را تست کن. مسیر تغییر رمز واقعی و reset اختصاصی در آزمون‌های دمو تغییر داده نشدند. هیچ نقصی که فقط احتمال بوده به عنوان exploit اثبات‌شده ثبت نشده است.

## بازبینی D.14.9-F در ۱۴۰۵/۰۹/۲۱

- وضعیت جدید بر گزارش تاریخی بالا مقدم است. انتخاب تصویر و حفظ نام هنگام انصراف تأیید شد. تصویر اصلی محصول ۱ موجود است و در صفحات بررسی‌شده تصویر خراب دیده نشد.
- مورد گزارش‌شده در آن تاریخ برای DEMO-07 در ثبت `6d460e8` برطرف شد. در مسیر `Gbook.Web/Areas/Administrator/Views/Product`، خط ۴۹ فایل `Edit.cshtml` و خط ۲۲ فایل `_Create.cshtml` اکنون «عنوان محصول» را نمایش می‌دهند.
- DEMO-08 نمایش حالت بدون سفارش تأیید شد. نمودار دارای سفارش، اجرای واقعی OTP و آزمون روی دستگاه فیزیکی هنوز تأیید نشده‌اند.
- سابقه نمایش اعلان به حساب و مرورگر وابسته است. حذف داده مرورگر یا تغییر دستگاه می‌تواند باعث نمایش دوباره شود.
- کنترل پشتیبان SQL انجام شد. بازیابی واقعی در دیتابیس جداگانه آزمایش نشده است.

</div>
