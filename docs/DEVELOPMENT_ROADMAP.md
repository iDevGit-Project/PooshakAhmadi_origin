# Development roadmap | حفظ شماره‌گذاری اصلی

فهرست زیر شماره‌های بازیابی‌شده است؛ عنوان‌هایی که شاهد ندارند Unknown می‌مانند. شناسه‌های مستندات REQ/AT/BL جدید هستند، نه شماره مرحله توسعه. وضعیت، هدف، فایل‌ها و آزمون‌های سطح اصلی در DEVELOPMENT_STATUS و ACCEPTANCE_TESTS آمده‌اند.

## تاریخچه سطح اصلی
- **D.1–D.12** — عناوین و ترتیب دقیق بازیابی نشده؛ Unknown. گفتگوهای اولیه ناقص؛ از Git/تاریخچه اصلی بازیابی شود، نه نام‌گذاری مجدد
- **D.13** — Category management؛ Confirmed and Completed. ۲۶ نوامبر مرحله جاری؛ نهایی‌سازی بعدی B.2 تأیید دمو؛ CategoryController و JS
- **D.14.1–D.14.4** — عنوان/عملیات دقیق بازیابی نشده؛ Unknown. شماره‌ها محفوظ؛ از تاریخچه Git استخراج
- **D.14.5** — ثبت اطلاعات پایه محصول؛ Confirmed and Completed. ProductController GET/POST Create؛ Stock=0 و inactive؛ تأیید کلی D.14.8، نه تست مستقل همه شاخه‌ها
- **D.14.6** — رنگ، سایز، SKU و موجودی؛ Confirmed and Completed. ProductVariantManagementController و CentralInventoryService؛ آزمون نهایی B.4
- **D.14.6.1 / D.14.6.1.2 / D.14.6.2** — شناسه‌های داخل کد تنوع؛ Code Provided but Not Confirmed. معنای دقیق زیرمرحله از comment سورس و Git؛ بدون نتیجه مستقل
- **D.14.7** — Central Inventory Integration؛ Confirmed and Completed. انبار و ثبت گردش؛ شواهد تصویری و تأیید کلی نقشه راه؛ D.14.7.1-C در View
- **D.14.8** — Product Management؛ Confirmed and Completed. ایجاد/ویرایش پایه، لیست، گالری؛ خطاهای جدید Edit در B.7 باز هستند
- **D.14.8.3-A / D.14.8.3-B** — Central Inventory Notice / Product Type Read Only؛ Code Provided but Not Confirmed. در Edit ارسالی دیده شده؛ Runtime مستقل نامشخص
- **D.14.9-A** — File Management Security؛ Confirmed and Completed. فاز اول در نقشه راه تأیید شده؛ SliderController/Gallery، FileService؛ audit SQL فاز دوم
- **D.14.9-B.1** — Brand Management؛ Confirmed and Completed. آماده دمو طبق آخرین نقشه راه؛ فایل نهایی برند و جزئیات تست مستقل بازیابی نشده
- **D.14.9-B.2** — Category Management؛ Confirmed and Completed. Category ZIP + FIX01؛ آزمون‌های نهایی مطابق نقشه راه تأیید دمو
- **D.14.9-B.3** — Product Property Values؛ Implemented but Not Verified. PPV ZIP؛ Build موفق طبق نقشه راه؛ Runtime نهایی باز

## زیرمرحله‌های مشاهده‌شده در سورس [S07,S11]
- D.14.9-A.2.3.3.1، D.14.9-A.2.3.8.6 (LoadData و شمارش زباله‌دان)، D.14.9-A.2.3.4.1 (ToggleStatus)، D.14.9-A.2.3.4.2، D.14.9-A.2.3.6.6.2 (LoadTrashModal)، D.14.9-A.2.3.5.1 (Restore بدون انتشار خودکار)، D.14.9-A.2.3.5.2. فایل SliderController ۷ دسامبر. تست مستقل هر شناسه Unknown؛ فاز اول طبق نقشه راه بسته شده.
- شناسه‌های تاریخی داخل ProductVariantManagementController: D.14.11.1.4، D.14.11.2.2.8، D.14.11.1.5.4.1، D.14.11.1.4.2.1، D.14.11.2.2.3.2، D.14.11.2.2.4.3، D.14.11.2.2.5.2، D.14.11.2.2.5.3، D.14.11.2.2.6.7.1. به B.4 renumber نشوند؛ رابطه دقیق تاریخی Unknown. فایل ۹ دسامبر مرجع.
- B.4.10 محدوده اصلاحات تأیید شد؛ B.4.12.2 Runtime Verification، FIX.01 دکمه Create، TEST-PVM-01..06، B.4.13 Final Module Approval؛ سایر زیرمرحله‌های B.4 با عنوان دقیق در دسترس نیستند.

## D.14.9-B.5 — شماره‌های اصلی
- **D.14.9-B.5.1 — UserManagementController Structural Audit**: UserManagementController و حفاظت Developer؛ Confirmed structural audit only.
- **D.14.9-B.5.2 — RoleController Structural Audit**: RoleController و ViewModels؛ Confirmed structural audit only.
- **D.14.9-B.5.3 — Identity Entity & ViewModel Audit**: ApplicationUser/Role، SystemRoles؛ Confirmed structural audit only.
- **D.14.9-B.5.4 — Permission & Policy Audit**: Permissions/Program، B.5.4.2 runtime handler/provider/factory؛ Confirmed structural audit only.
- **D.14.9-B.5.5 — Privilege Escalation & Account Protection**: B.5.5.1 DbInitializer و AccountController؛ Confirmed structural audit only.
- **D.14.9-B.5.6 — User Lifecycle Integrity**: B.5.6.1 AuthService/RefreshToken/Profile؛ B.5.6.2 Caller audit پیشنهاد شد ولی متوقف؛ In Progress (historical; stopped).
- **D.14.9-B.5.7 — Role Lifecycle Integrity**: Role lifecycle و transaction؛ بررسی تکمیلی متوقف؛ In Progress (historical; stopped).
- **D.14.9-B.5.8 — Authentication & Session Integrity**: Cookie/JWT و Session؛ بررسی تکمیلی متوقف؛ In Progress (historical; stopped).
- **D.14.9-B.5.9 — Views & JavaScript Audit**: ممیزی کامل View انجام نشد؛ سازگاری موجود حفظ شد؛ In Progress (historical; stopped).
- **D.14.9-B.5.10 — Final Implementation Scope**: محدوده ضروری تثبیت و ممیزی متوقف؛ Implemented but Not Verified.
- **D.14.9-B.5.11 — Integrated Implementation**: ۹ فایل ZIP، AuthService FIX.01؛ Confirmed and Completed.
- **D.14.9-B.5.12 — Build & Runtime Verification**: Build موفق و URM-01..10 موفق؛ Confirmed and Completed.
- **D.14.9-B.5.13 — Final Module Approval**: DEMO READY در محدوده آزمون؛ Confirmed and Completed.

## مسیر اجرایی بعدی (بدون زیرمرحله‌سازی جدید)
1. D.14.9-B.7: Edit FIX.02، تصاویر، Console، کارت/نمودار/منو/Responsive. وابسته به نسخه واقعی Git. تأیید کاربر.
2. D.14.9-C + D.14.9-D + D.14.9-E: یک QA یکپارچه؛ PPV، ارتباط SKU و قیمت/موجودی، دسترسی مستقیم و منو. عدم تکرار آزمون‌های تأییدشده مگر regression مرتبط. تأیید کاربر.
3. D.14.9-F: Backup مصوب، Seed off، Build/Runtime، داده واقعی/آزمایشی، ثبت Git Review و tag پیشنهادی پس از تأیید. Administrator DEMO RELEASE v1.0.
4. StoreFront Development: بررسی قالب/Route/سرویس موجود در repo، اتصال کاتالوگ/فیلتر/SKU، فروش تکی/پکی/عمده طبق قواعد واقعی، قیمت و تخفیف، سبد، Checkout، رزرو، سفارش و درگاه، تست موبایل/SEO. شماره اصلی جدید را خودسرانه تعیین نکن. Demo کل فروشگاه و تحویل نهایی معیارهای جدا دارند.
