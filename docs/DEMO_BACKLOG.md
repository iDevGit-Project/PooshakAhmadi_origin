# Demo backlog | صف اجرایی Codex

| شناسه | مرحله | اولویت | کار و معیار Done | وضعیت/وابستگی |
|---|---|---|---|---|
| BL-01 | B.7 | P0 | تطبیق Edit.cshtml واقعی با FIX.02، یک input متصل به ImageFile، label مستقیم، حذف toggleDigitalSection، حفظ قرارداد | Code Provided but Not Confirmed؛ نخستین اقدام |
| BL-02 | B.7 | P1 | کنترل File Dialog و نام فایل، Cancel، ذخیره با/بدون فایل؛ مسیر تصویر قدیمی/Avatar را از DOM و wwwroot بررسی و اصلاح حداقلی | In Progress؛ BL-01 |
| BL-03 | B.7 | P1 | DASH-01..09، کارت/نمودار/منو/RTL و Console، BrowserLink فقط محیط توسعه | In Progress؛ BL-02 |
| BL-04 | C | P0 | PPV Runtime و QA یکپارچه؛ اعلان‌ها، Loader، لینک‌ها؛ بدون تکرار CRUDهای موفق | Planned؛ تأیید B.7 |
| BL-05 | D | P0 | کنترل محصول/تنوع/قیمت/موجودی واقعی و data demo؛ تست‌های PVM قبلی مبنا | Planned؛ BL-04 |
| BL-06 | E | P0 | Developer/SuperAdmin/Admin و direct URL/Policy/UI؛ حساب غیرفعال فقط در محیط test | Planned؛ BL-04 |
| BL-07 | F | P0 | یک Build و اجرای نهایی، Seed off، Backup مصوب، Git Review و tag پس از اجازه؛ نام برند قدیمی UI | Planned؛ BL-04..06 |
| BL-08 | StoreFront | P0 | خواندن سورس Ecomus و سرویس‌ها؛ صفحه لیست/جزئیات و فیلتر، SKU فعال و موجودی معتبر | Planned؛ Gate A و تأیید |
| BL-09 | StoreFront | P0 | قواعد فروش تکی/پکی/عمده از قرارداد یا implementation واقعی، اعتبارسنجی سمت سرور و قیمت | Unknown جزئیات؛ BL-08؛ عدم فرض اعداد |
| BL-10 | StoreFront | P0 | سبد و تغییر تعداد، Checkout Preview، رزرو و expiry، عدم over-sell | Planned؛ BL-09 |
| BL-11 | StoreFront | P0 | مشتری/آدرس/ارسال/ثبت سفارش/مالکیت، پرداخت زرین‌پال در صورت دسترسی معتبر و verify callback | Planned؛ BL-10؛ مدارک درگاه |
| BL-12 | StoreFront | P1 | محتوا، فیلتر، تماس، SEO، موبایل، آفر، فروش تلفنی طبق REQ | Planned؛ داده کارفرما |
| BL-13 | Demo | P0 | End-to-End و release کل فروشگاه، ارائه به آقای احمدی | Planned؛ Gate B |
| BL-14 | Final | P2 | سخت‌گیری Production و بدهی‌های ثبت‌شده KNOWN_ISSUES، تکمیل موارد توافقی | Planned؛ تأیید جداگانه |

## روش اجرا
در نخستین نشست Codex فقط BL-01 تا BL-03 در محدوده B.7. با خواندن فایل موجود از دوباره‌کاری جلوگیری کن. برای خطای 404 ابتدا تشخیص مسیر/فایل فیزیکی؛ برای تأخیر فایل ابتدا native input؛ اگر همچنان تأخیر دارد، Windows Dialog/مرورگر را از JS جدا کن. تغییر FileService، DB و عمومی loader بدون شاهد ممنوع. نتیجه را با فایل/خط/تست و Git diff گزارش کن. پس از تأیید کاربر بسته دوم C+D+E و سپس F. برای ابهامات مستقل، backlog را نگه دار و کارهای مستقل را ادامه بده.
