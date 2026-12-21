<div dir="rtl" lang="fa">

# منابع و حدود شواهد

منابع فقط از همین پروژه انتخاب شده‌اند. جستجوی Library نتایج پروژه‌های دیگر هم برگرداند که کنار گذاشته شدند. شناسه S برای ردیابی داخلی است. نام فایل‌ها دقیقاً نام snapshot ارسالی است؛ فایل‌های دارای اطلاعات شخصی/اسرار در ZIP کپی نشده‌اند. ZIP انتقال شامل مستندات است نه سورس یا DB.

| شناسه | منبع | پوشش و نوع شاهد |
|---|---|---|
| S01 | گفتگوی جاری، مراحل TEST-PVM-04/05/06 تا B.5/6/7 و درخواست انتقال ۱۲ دسامبر | تأیید مستقیم کاربر، گزارش assistant و آخرین موعد؛ تفاوت این دو حفظ شده |
| S02 | بازیابی گفتگوهای همین پروژه، ۱۰/۱۳/۱۵/۱۹ اکتبر، ۱۶/۲۶/۲۷ نوامبر، ۷ و ۱۲ دسامبر | نیازمندی‌ها و قرارداد، D.13/14.6، ZIP-only، عدم حذف، دمو end-to-end، SQL audit فاز دوم؛ گزیده نه transcript کامل |
| S03 | `پیشنهاد_مقدماتی_پوشاک_احمدی(1)(1).docx` | متن واقعی XML سند ۰۵۰۷۱۸، ۱۸ مهر، بندهای ۱ تا ۱۲؛ قرارداد مقدماتی نه اصلی |
| S04 | `Pasted text(9).txt`, `Pasted text(10).txt`, `Pasted text.txt`, `Pasted text(1).txt` تا `(8).txt` | قالب Ecomus/HTML و فارسی‌سازی؛ قطعات موجود نه استقرار واقعی |
| S05 | `Pasted text(20261118-153235).txt`, `Pasted text(20261121-141228).txt`, `Pasted text(20261126-160930).txt`, `Pasted text(20261209-122306).txt`, `Pasted text(20261123-150147).txt`, `Pasted text(20261123-155157).txt`, `Pasted text(20261123-155659).txt` | Context و Migration و SQL script؛ نسخه تاریخی EF 8.0.20؛ استخراج جدول/قیود از فایل‌ها |
| S06 | `Pasted text(20261127-100239).txt`, `Pasted text(20261127-164601).txt`, `Pasted text(20261127-164941).txt`, `Pasted text(20261127-172305).txt`, `Pasted text(20261123-095500).txt`, `Pasted text(20261123-151606).txt`, `file.zip` | Inventory/Pricing/Order/price entities؛ متدها و قواعد از سورس؛ تست end-to-end نامشخص |
| S07 | `Pasted text(20261203-114211).txt`, `Pasted text(20261203-125930).txt`, `Pasted text(20261205-131313).txt`, `Pasted text(20261207-131604).txt` | Gallery و Slider، کد و شماره‌های مرحله |
| S08 | `Pasted text(20261127-095054).txt`, `Pasted text(20261127-102416).txt`, `Pasted text(20261201-102443).txt`, `Pasted text(20261201-133717).txt`, `Pasted text(20261202-124811).txt`, `Pasted text(20261202-191403).txt` | ProductController، Create/Edit/Index/JS، قرارداد پایه |
| S09 | `Pasted text(20261126-155014).txt`, `Pasted text(20261126-170224).txt`, `Pasted text(20261207-194801).txt`, `Category_Final_D14_9_B_2.zip`, `Category_Runtime_FIX01.zip` | Category و package؛ وضعیت از گفتگو |
| S10 | `Pasted text(20261209-091529).txt`, `PPV_Final_D14_9_B_3.zip` | PPV controller/view، Build گزارش‌شده، Runtime باز |
| S11 | `Pasted text(20261127-153058).txt`, `Pasted text(20261209-112315).txt`, `Pasted text(20261209-124510).txt`, `PVM_Final_D14_9_B_4.zip`, `PVM_FIX01/` | PVM، شناسه‌های تاریخی، تست‌های کاربر در S01 |
| S12 | `Pasted text(20261210-215303).txt`, `Pasted text(20261210-220505).txt`, `Pasted text(20261211-081003).txt`, `Pasted text (2)(3).txt`, `Pasted text(20261211-084702).txt`, `Pasted text(20261211-111315).txt`, `Pasted text(20261211-133208).txt`, `B5_Demo_Final_D14_9.zip`, `AuthService.cs`؛ کلاس‌های inline در گفتگوی جاری | Identity/Role/Permission/Program/AuthService و اصلاحیه؛ Build و URM از کاربر |
| S13 | گفتگو B.6 و Program/Context | SiteSettings شش آزمون موفق، فایل اختصاصی دقیق نامشخص |
| S14 | `Pasted text(20261211-194349).txt`, `Edit.cshtml`, `image(20261211-161643).webp`, `image(20261211-181919).webp` | آخرین خطاها و FIX.02؛ تصویر از گفتگو و کد؛ Runtime جدید تأیید نشده |

## شواهد مخزن محلی در ۲۲ آذر ۱۴۰۵

مبنای تطبیق، شاخهٔ `release/demo-1405-09-30` و ثبت `6d460e808691c434fdcd5cf20857d8532d9333b7` است. تغییرات پنل با `a0398f8` مقایسه شد. در `Gbook.Web/Areas/Administrator/Views/Product/Edit.cshtml`، ورودی `ImageFile` در خط ۲۴۴ و برچسب متناظر در خط ۲۴۶ قرار دارند. نتایج گزارش‌شدهٔ کاربر در [آزمون‌های پذیرش](ACCEPTANCE_TESTS.md) از مشاهدهٔ کد تفکیک شده‌اند.

## محدودیت‌های منابع اولیهٔ انتقال

- فایل‌های mounted شامل متن‌های C#/Razor/JS/SQL، ZIP و تصاویر آزمون هستند. فهرست/سربرگ فایل‌های متنی و محتواهای مرتبط، متن سند مقدماتی، migration، Context، engine و بخش‌های اصلی گفتگو بررسی شده‌اند. همه تصاویر تاریخی تک‌به‌تک بازخوانی نشده‌اند؛ تصاویر موجودی و نمودارهای تولیدشده شاهد کمکی‌اند، نه اثبات تست. همه گفتگوهای D.1–D.12 و D.14.1–4 و هر زیرمرحله تاریخی بازیابی نشده‌اند. هیچ شماره یا نتیجه مستقل اختراع نشده است.
- در منابع اولیه، قرارداد امضاشده، پیوست قواعد فروش، وضعیت پرداخت مالی، مدارک درگاه، دامنه و روش ارسال کامل نبودند. نسخهٔ ابزار ساخت و چارچوب‌های هدف از مخزن محلی در [معماری](ARCHITECTURE.md) ثبت شده‌اند.
- برای اصلاحیهٔ `FIX.02`، ثبت `f3780f8` و تأیید کاربر دربارهٔ انتخاب تصویر بر گزارش تحویل اولیه مقدم‌اند. در سوابق احراز هویت نیز `AuthService.cs FIX.01` بر نسخهٔ بستهٔ B5 تقدم دارد.

## فایل‌های اولیه و مقادیر `SHA-256` برای تطبیق نسخهٔ انتقال
- `پیشنهاد_مقدماتی_پوشاک_احمدی(1)(1).docx` — `b4d291032702c216e299e2bf3b7cf279ab151d8ead2f6837036f6ff56821fd5c`
- `B5_Demo_Final_D14_9.zip` — `106c86e694566cd15f073eed3305aa528273d5dc95c0a5c2e5fac4fccc21f800`
- `AuthService.cs` — `5aafae2bf629d3a753a1841fa9266ac49b4ba0b94f71c6dc900db2a5dd03c9f1`
- `Edit.cshtml` — `6ebc89049772774c7b31786008371d3b3e7d6832857f57933d71c3235f9f141c`
- `Category_Final_D14_9_B_2.zip` — `c98554ee97f1edb302b4d384837347bf84e3effa1857aa35cf7041dedfa9f909`
- `Category_Runtime_FIX01.zip` — `2dce3ec455e94166ec5589f132e83f8d4a27bd6b32d10a498b664f555ecd202f`
- `PPV_Final_D14_9_B_3.zip` — `3749bcd5d2c1be653af291cff905c50598a4ec5abe2745dca1577abd658623ac`
- `PVM_Final_D14_9_B_4.zip` — `b0e47e0aef1e82a1d62c0bfdd0211cedcc0270978ee6ec70c1cfdb292ec00841`
- `file.zip` — `0a81b3d6d2f157bd236587261265d8fae386b31bcb665993c0c5286c3e104149`
- `Pasted text(20261209-122306).txt` — `d3362fbc5329edc8f4a9deb3f2067330c3f568da3dd694bb26817cb09d8672fb`
- `Pasted text(20261123-155659).txt` — `e252de31d45c738f5055401bb6a15d39c0077f26153b53e6f6b96d3d64a46996`

</div>
