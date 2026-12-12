# Development status | وضعیت مستند

وضعیت‌ها براساس آخرین شاهد و دامنه آزمون هستند. تأیید کلی نقشه راه برای مراحل قدیمی به معنای وجود log مستقل نیست. مبنای بررسی Git پیش از ثبت تغییرات F روی شاخه release/demo-1405-09-30 برابر f3780f8 بود.

| مرحله | عنوان | وضعیت | شاهد/باقی‌مانده |
|---|---|---|---|
| D.1–D.12 | عناوین و ترتیب دقیق بازیابی نشده | Unknown | گفتگوهای اولیه ناقص؛ از Git/تاریخچه اصلی بازیابی شود، نه نام‌گذاری مجدد |
| D.13 | Category management | Confirmed and Completed | ۲۶ نوامبر مرحله جاری؛ نهایی‌سازی بعدی B.2 تأیید دمو؛ CategoryController و JS |
| D.14.1–D.14.4 | عنوان/عملیات دقیق بازیابی نشده | Unknown | شماره‌ها محفوظ؛ از تاریخچه Git استخراج |
| D.14.5 | ثبت اطلاعات پایه محصول | Confirmed and Completed | ProductController GET/POST Create؛ Stock=0 و inactive؛ تأیید کلی D.14.8، نه تست مستقل همه شاخه‌ها |
| D.14.6 | رنگ، سایز، SKU و موجودی | Confirmed and Completed | ProductVariantManagementController و CentralInventoryService؛ آزمون نهایی B.4 |
| D.14.6.1 / D.14.6.1.2 / D.14.6.2 | شناسه‌های داخل کد تنوع | Code Provided but Not Confirmed | معنای دقیق زیرمرحله از comment سورس و Git؛ بدون نتیجه مستقل |
| D.14.7 | Central Inventory Integration | Confirmed and Completed | انبار و ثبت گردش؛ شواهد تصویری و تأیید کلی نقشه راه؛ D.14.7.1-C در View |
| D.14.8 | Product Management | Confirmed and Completed | ایجاد/ویرایش پایه، لیست، گالری؛ خطاهای جدید Edit در B.7 باز هستند |
| D.14.8.3-A / D.14.8.3-B | Central Inventory Notice / Product Type Read Only | Code Provided but Not Confirmed | در Edit ارسالی دیده شده؛ Runtime مستقل نامشخص |
| D.14.9-A | File Management Security | Confirmed and Completed | فاز اول در نقشه راه تأیید شده؛ SliderController/Gallery، FileService؛ audit SQL فاز دوم |
| D.14.9-B.1 | Brand Management | Confirmed and Completed | آماده دمو طبق آخرین نقشه راه؛ فایل نهایی برند و جزئیات تست مستقل بازیابی نشده |
| D.14.9-B.2 | Category Management | Confirmed and Completed | Category ZIP + FIX01؛ آزمون‌های نهایی مطابق نقشه راه تأیید دمو |
| D.14.9-B.3 | Product Property Values | Implemented but Not Verified | PPV ZIP؛ Build موفق طبق نقشه راه؛ Runtime نهایی باز |
| D.14.9-B.4 | Product Variant Management | Confirmed and Completed | Build و TEST-PVM-01..06 به تأیید کاربر؛ ZIP و FIX01؛ قیود و شرایط مرزی مستقل باز |
| D.14.9-B.5 | User & Role Management | Confirmed and Completed | B5 ZIP + AuthService FIX.01؛ Build و TEST-URM-01..10 تأیید کاربر |
| D.14.9-B.6 | Site Settings | Confirmed and Completed | TEST-SET-01..06 تأیید کاربر؛ تغییر تنظیمات حساس انجام نشد |
| D.14.9-B.7 | Administrator Dashboard Finalization | Confirmed and Completed | پیشخوان هر سه نقش و وضعیت بدون سفارش بررسی شد. |
| D.14.9-B.7 / Product Edit Runtime FIX.02 | انتخاب تصویر | Confirmed and Completed | کاربر سرعت باز شدن و حفظ نام فایل پس از انصراف را تأیید کرد. |
| D.14.9-C | Quality Assurance | Confirmed and Completed | AT-C01 و AT-C02، ویژگی موقت حذف منطقی شد و صفحات مدیریتی بررسی شدند. |
| D.14.9-D | Final SKU Verification | Confirmed and Completed | AT-D01 و AT-D02، دو تنوع فعال، یک پیش‌فرض، ۸ واحد آزاد و سامان‌دهی داده‌های دمو. |
| D.14.9-E | Permissions Finalization | Confirmed and Completed | AT-E01 و AT-E02، نشست حساب غیرفعال رد شد و پس از فعال‌سازی مجدد به ورود نیاز داشت. |
| D.14.9-F | Administrator Demo Readiness | In Progress | بازبینی Git و آماده‌سازی نسخه محلی. تأیید نهایی انتشار باز است. |
| StoreFront Development | اتصال قالب و جریان خرید | Planned | سورس قالب و زیرساخت سرویس موجود؛ اجرای end-to-end نامشخص |

## DEMO-09 | ۱۴۰۵/۰۹/۲۱

- آخرین Build مستقل بدون Restore با صفر خطا و ۲۰۹ هشدار انجام شد. آزمون مرورگر روی اجرای محلی پورت ۷۱۹۶ انجام شد. اجرای مستقل همان خروجی Build تأیید نشده است.
- در مرورگر، ۲۲ صفحه در ۸ عرض، چهار فرم بازشو در پنج عرض و فرم ورود در ۱۲ اندازه بررسی شدند. هر دو راهنمای مدیر و مدیر ارشد و سه زبانه تنظیمات نیز بررسی شدند. این نتایج به چیدمان و تعامل‌های آزموده‌شده محدود است.
- نسخه پشتیبان SQL با CHECKSUM و VERIFYONLY بررسی شد. پشتیبان محلی سورس و uploads شامل اصلاحات موبایل است. تنظیمات بررسی‌شده Seed را فعال نکرده‌اند.
- اطلاعیه‌های محلی و وضعیت دیتابیس با Git منتقل نمی‌شوند. پیش از استقرار، تطبیق فایل‌های آپلودی و دیتابیس ضروری است. اسلایدر ۲ تنها اسلایدر فعال است.
- DEMO-07، DEMO-08 و DEMO-10 تا رسیدگی به برچسب‌های باقی‌مانده، نمودار دارای سفارش و تأیید کاربر باز هستند. منبع معیارهای آزمون ACCEPTANCE_TESTS.md است.
