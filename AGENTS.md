# AGENTS.md — PooshakAhmadi-Shop

## Mission / شروع کار
این مخزن فقط فروشگاه اینترنتی پوشاک احمدی است. اولویت Critical؛ دمو ۳۰ آذر ۱۴۰۵، تحویل نهایی ۳۰ دی ۱۴۰۵. ابتدا `docs/PROJECT_CONTEXT.md`، `docs/DEVELOPMENT_STATUS.md`، `docs/DEMO_BACKLOG.md` و `docs/KNOWN_ISSUES.md` را بخوان. سپس `CLIENT_REQUIREMENTS.md` و `ACCEPTANCE_TESTS.md` را مبنا قرار بده. نقطه شروع D.14.9-B.7، بررسی Product Edit Runtime FIX.02 است، نه بازنویسی مدیریت محصول یا B.5.

## قواعد الزام‌آور
- فقط روی همین repository کار کن. Clean Architecture و جهت وابستگی‌ها، namespaceهای واقعی (Gbook و PooshakAhmadi)، قراردادهای MVC/API، Route، DI، ViewModel، Entity، ID عناصر و Sectionهای Razor را حفظ کن.
- قبل از تغییر، `git status --short`، شاخه و HEAD و فایل واقعی را بخوان؛ تغییرات محلی کاربر را حفظ کن. فایل‌های این handover مستندند و جایگزین سورس واقعی نیستند. نسخه قبلی ZIP را کورکورانه روی repository کپی نکن.
- از ایجاد Service/Entity/Repository/Permission جدید، تغییر عمومی loader، بازنویسی سراسری و تغییر namespace گروهی اجتناب کن. کوچک‌ترین اصلاح سازگار را انجام بده. هیچ رکورد، محصول، دسته‌بندی یا گزینه‌ای را خودسرانه حذف نکن؛ موارد ناموجود طبق قواعد فعلی غیرفعال شوند.
- هیچ Migration، database update، Seed، SQL تغییردهنده، تغییر ConnectionString یا تغییر داده عملیاتی بدون مجوز صریح. تست تغییردهنده فقط روی محیط و داده آزمایشی تأییدشده. از پرداخت واقعی و SMS واقعی بدون مجوز اجتناب کن. اسرار، OTP، Token، رمز و اطلاعات مشتری را در مستندات/Git/Log ثبت نکن.
- شماره‌گذاری اصلی مراحل را حفظ کن. شناسه‌های تاریخی D.14.11 را به شماره جدید تبدیل نکن. زیرمرحله جدید تنها در صورت ضرورت و با تأیید کاربر. قبل از ورود به مرحله بعد تأیید کاربر لازم است؛ اما برای یک مرحله مصوب، کار را به زنجیره درخواست فایل یا ممیزی بی‌پایان تبدیل نکن.
- رابط فارسی RTL، اعداد و تاریخ شمسی در نمایش در صورت سازگاری با الگوی فعلی؛ SKU/کد/مسیر LTR، واحد تومان در نمایش فعلی؛ دقت decimal، model binding فرهنگ fa-IR و قالب موجود را حفظ کن. نام تجاری پوشاک احمدی؛ اصطلاحات قدیمی کتاب/ناشر را تنها در UI و در محدوده مجاز اصلاح کن، نه در schema.
- قواعد SKU، موجودی فیزیکی/رزرو/آزاد، تاریخچه، قیمت و سطح دسترسی سمت سرور را حفظ کن. UI تنها لایه حفاظتی نیست. DeveloperOnly باید در Runtime اعمال شود؛ Developer واقعی فعال؛ SuperAdmin طبق سلسله‌مراتب؛ نام نقش‌های سیستمی تغییر نکند.
- در پایان تغییرات یک Build یکپارچه با فرمان سازگار با Solution واقعی و تست‌های هدفمند اجرا کن؛ اگر SDK/DB/Browser در دسترس نیست وضعیت Not Verified ثبت کن، نه PASS. برای کاربر فایل کامل هماهنگ یا diff قابل بررسی فراهم کن؛ بسته جایگزینی بیرون از Git فقط ZIP. هیچ commit/push/tag خودکار بدون تأیید.
- برای Git Review: خلاصه، مسیر فایل‌ها، علت، diff، نتایج واقعی، ریسک، rollback پیشنهادی و وضعیت acceptance. مستندات DEVELOPMENT_STATUS، CHANGELOG و KNOWN_ISSUES را به‌روز کن. اگر یک مورد مبهم است فقط همان مورد را Unknown ثبت کن و کار مستقل را ادامه بده.

## چرخه نخست در Codex
۱. بدون تغییر فایل یا دیتابیس: Solution و .csproj، `git status --short`، `git log -5 --oneline`، مسیر واقعی Edit.cshtml و تفاوت FIX.02 را پیدا کن. ۲. اگر Fix موجود است دوباره اعمال نکن؛ اگر نیست فقط اصلاح هدفمند انتخاب فایل و تابع قدیمی را با تأیید محدوده انجام بده. ۳. B.7 را طبق Acceptance Tests ببند. ۴. پس از تأیید کاربر C+D+E را یک چرخه اجرا کن؛ سپس F. ۵. بعد از تأیید Administrator وارد StoreFront شو؛ تعهد دمو کل فروشگاه مستقل است.

## وضعیت‌ها
Confirmed and Completed = تأیید کاربر در محدوده مشخص؛ نه تأیید همه شرایط مرزی. Implemented but Not Verified = پیاده‌سازی گزارش/مشاهده شده ولی تست ندارد. Code Provided but Not Confirmed = فقط سورس/بسته تحویل شده. In Progress / Planned / Blocked / Rejected / Unknown به معنی دقیق خود. درصد کل پروژه بدون معیار اندازه‌گیری اعلام نشود.

# CODEX-ECO v1.0

When CODEX-ECO is requested:

- Implement only the requested task.
- Inspect only relevant files and dependencies.
- Use targeted file and symbol searches.
- Avoid full repository scans unless necessary.
- Reuse existing architecture, services and components.
- Keep changes minimal and production-ready.
- Do not refactor unrelated code.
- Do not rewrite entire files unnecessarily.
- Avoid speculative fixes and repeated attempts.
- Do not use parallel agents unless requested.
- Run focused builds and relevant tests.
- Preserve security and data integrity.
- Preserve Persian RTL and existing UI conventions.
- Never overwrite unrelated user changes.
- Do not update packages, modify database schemas,
  commit or push without approval.
- Never expose secrets or connection credentials.
- Return only:
  1. Changes
  2. Modified files
  3. Validation results
  4. Remaining issues
- Stop when acceptance criteria are satisfied.