# Acceptance tests | معیار پذیرش و شواهد

PASS فقط با شاهد کاربر یا اجرای ثبت‌شده. آزمون‌های قبلی را بدون علت تکرار نکن. داده عملیاتی/رمز اصلی را تغییر نده. همه موارد جدید روی محیط آزمایشی تأییدشده. ثبت: تاریخ، commit، نقش، داده ورودی، انتظار، نتیجه واقعی، log/screenshot، PASS/FAIL/Not Run، rollback.

## آزمون‌های تأییدشده پنل
| شناسه | انتظار | شاهد |
|---|---|---|
| TEST-PVM-01 | بارگذاری جدول تنوع | PASS کاربر/نقشه راه |
| TEST-PVM-02 | ایجاد SKU، عدم SKU/ترکیب تکراری | PASS؛ تأیید نهایی سه بخش |
| TEST-PVM-03 | قیمت اعشاری دقیق، جلوگیری از صفر/تخفیف بیشتر/سه اعشار | PASS؛ قیمت 875000.25 و 820000.05؛ تاریخچه SQL مستقل نیست |
| TEST-PVM-04 | تغییر پیش‌فرض، جلوگیری غیرفعال کردن default، deactivate/reactivate | PASS صریح کاربر |
| TEST-PVM-05 | cancel/delete/archive، عدم ثبت دوباره SKU، restore inactive/nondefault، reactivate | PASS صریح + Build |
| TEST-PVM-06 | حفاظت stock مثبت، موجودی آزاد 4/4/0 و جمع 8، کنترل یکتایی و قیمت نامعتبر | PASS کاربر در محدوده سه بخش؛ reservation concurrency مستقل نیست |
| TEST-URM-01..10 | ورود Developer، نقش‌ها، create/edit/delete test role، permission grant/revoke، Developer read-only، کاربران، عکس پروفایل، SuperAdmin محدود، Admin مجاز، Logout | PASS کلی کاربر بعد از Build FIX.01 |
| TEST-SET-01..06 | باز شدن، نمایش داده، ویرایش غیرحیاتی، persistence، بازگردانی مقدار، دسترسی | PASS کلی کاربر |

داده تاریخی B.4: محصول غیرفعال؛ SHIRT-BLK-M پایه 850000 تخفیف 790000 موجودی آزاد 4 default؛ SHIRT-BLK-L پایه 950000 تخفیف 850000 موجودی 4؛ TEST-PVM-GRY-M خاکستری M پایه 875000.25 تخفیف 820000.05 موجودی 0 nondefault. این snapshot تاریخی است؛ داده جاری را از Git/محیط test بخوان؛ تغییر SQL ممنوع. URM نقش TestDemoRole و Permissions.Brands.View؛ از نقش‌های اصلی برای mutation تست استفاده نشود.

## B.7 — آزمون باز
| شناسه | عملیات | انتظار | وضعیت |
|---|---|---|---|
| TEST-EDIT-01 | باز کردن Edit | بدون ReferenceError | Not Run بعد FIX.02 |
| TEST-EDIT-02 | کلیک label انتخاب تصویر | File Dialog مستقیم بدون AJAX/loader | Not Run |
| TEST-EDIT-03 | انتخاب فایل معتبر | نمایش نام و bind ImageFile | Not Run |
| TEST-EDIT-04 | Cancel | حفظ وضعیت پیشین | Not Run |
| TEST-EDIT-05 | ذخیره تصویر جدید | نمایش و URL بدون 404 | Not Run |
| TEST-EDIT-06 | ذخیره بدون فایل | تصویر قبلی حفظ | Not Run |
| TEST-DASH-01..09 | ورود، کارت/نمودار، لینک منو، سه نقش، responsive، console | داده واقعی و بدون خطای مسدودکننده | جزئی مشاهده؛ تأیید کامل باز |

## C+D+E — چرخه نهایی
| شناسه | پیش‌شرط و عملیات | انتظار |
|---|---|---|
| AT-C01 | PPV: ویژگی مجاز روی محصول آزمایشی، CRUD مطابق قواعد | نمایش/ذخیره/حذف منطقی و کنترل اعتبار، عدم تخریب SKU |
| AT-C02 | پیمایش دسته→محصول→گالری→تنوع→انبار | لینک سالم، اعلان و loader درست، بدون JS error |
| AT-D01 | خواندن محصول و SKU فعال و قیمت و انبار | price/discount و موجودی آزاد سازگار، default یکتا |
| AT-D02 | داده آزمایشی | تعیین تکلیف با مجوز؛ بدون حذف داده اصلی/SQL |
| AT-E01 | سه نقش و URL مستقیم مدیریت نقش/کاربران/محصول | فقط مجاز؛ SuperAdmin Developer و سایر SuperAdmin را نبیند؛ منو و سرور هماهنگ |
| AT-E02 | anonymous/forbidden و stale account در test | رد دسترسی، بدون افشای داده؛ بدون تغییر رمز واقعی |

## F — Release checklist
DEMO-01 Build، 02 اجرا، 03 Backup DB، 04 Backup سورس/uploads، 05 Seed off، 06 داده آزمایشی، 07 نام تجاری، 08 کارت‌های داشبورد، 09 Git Review/commit/tag با اجازه، 10 تأیید کاربر/نسخه قابل ارائه. همه باز تا اجرای واقعی.

## StoreFront — معیارهای پیشنهادی مبتنی بر REQ
| شناسه | سناریو | معیار |
|---|---|---|
| AT-SF01 | نمایش دسته/برند/محصول و فیلتر رنگ/سایز | فقط موارد قابل فروش و داده واقعی، responsive |
| AT-SF02 | انتخاب SKU، قیمت و تخفیف | ترکیب درست؛ قیمت سمت سرور؛ غیرفعال/ناموجود رد |
| AT-SF03 | تکی/پکی/عمده زیر/در آستانه مصوب | واحد واقعی، قیمت مصوب و جلوگیری از oversell؛ اعداد از قرارداد |
| AT-SF04 | افزودن/تغییر/حذف سبد | totals دقیق؛ تغییر قیمت/موجودی مجدداً بررسی |
| AT-SF05 | رزرو، expiry، cancel و درخواست همزمان | reserved<=stock، آزادسازی و عدم رزرو/سفارش تکراری |
| AT-SF06 | آدرس/ارسال/ثبت سفارش | مالکیت، مبلغ و status/history درست |
| AT-SF07 | پرداخت موفق/ناموفق/لغو و callback تکراری/نامعتبر | verify سرور، مبلغ و سفارش صحیح، idempotency؛ فقط sandbox/test مجاز |
| AT-SF08 | ورود/OTP/refresh و حساب غیرفعال | نقش و وضعیت واقعی، عدم OTP log، عدم صدور غیرمجاز، recovery بسته مطابق فاز |
| AT-SF09 | تخفیف خودکار و below-cost | آستانه معتبر، suppression/replenishment، approval واقعی، history |
| AT-SF10 | موبایل، SEO، محتوا و تماس/فروش تلفنی | معیارهای REQ-11..18؛ بدون placeholder |

این آزمون‌ها هنوز Not Run هستند مگر شاهد جدید در repo ثبت شود. برای قواعد ناشناخته AT-SF03/09 نتیجه را تا تأیید قرارداد Unknown نگه دار. تست تخصصی Production شامل concurrency، DB constraints، session revocation و backup restore جداگانه است.
