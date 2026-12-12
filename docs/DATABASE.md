# Database | SQL Server

## حفاظت و راه‌اندازی
نام DB در Program ارسالی `DB_ShopPooshakAhmadi`؛ ConnectionString key `conPooshakAhmadiSQL`. Startup نام DB، CanConnectAsync و PendingMigrations را بررسی می‌کند و در صورت شکست متوقف می‌شود. Seed فقط با `DatabaseInitialization:EnableInitialSeeding=true`؛ عادی false. هیچ اطلاعات اتصال، نام سرور یا رمز در این مستند ثبت نشده. DB واقعی و migration history به صورت زنده بررسی نشده‌اند.

EF Context: `Gbook.Domain.Context.ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>`، partial. نسخه‌های Context ۱۸/۲۱/۲۶ نوامبر و ۹ دسامبر موجود؛ جدیدترین سورس ارسالی ۹ دسامبر است نه تضمین HEAD. فایل migration افزایشی `MIG_AddPooshakAhmadiCommerceModules_14050902` و Initial `MIG_Initial_PooshakAhmadi_14050902` هر دو موجودند؛ SQL script دارای migration ID `20261123155141_MIG_Initial_PooshakAhmadi_14050902` و ProductVersion `8.0.20` است. این‌ها منابع تاریخی‌اند؛ ترتیب واقعی اعمال را از Git و محیط مجاز به صورت read-only بررسی کن. اجرای هرکدام ممنوع بدون تأیید.

## جدول‌های مشاهده‌شده در Initial migration [S05]
`AspNetRoles`, `AspNetUsers`, `Author`, `Banners`, `BlogPosts`, `Brands`, `Categories`, `DeveloperNotes`, `ProductAttributes`, `SiteSettings`, `Sliders`, `Warehouses`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`, `Customers`, `OtpCodes`, `RefreshTokens`, `Products`, `ProductAttributeValues`, `CustomerAddresses`, `CustomerShoppingCarts`, `ProductAuthor`, `ProductFeatures`, `ProductImages`, `ProductReviews`, `ProductVariants`, `SpecialOffers`, `ProductAttributeAssignments`, `Orders`, `AutomaticDiscountRules`, `CustomerShoppingCartItems`, `SalesChannelPrices`, `VariantAttributeValues`, `WarehouseInventories`, `OrderStatusHistories`, `AutomaticDiscountStates`, `InventoryReservations`, `InventoryTransactions`, `OrderItems`, `ProductPriceHistories`, `WarehouseProductPrices`.

## روابط و قواعد
- Product به Category/Brand، ProductVariant، ProductImage، ProductFeature و ProductReview؛ ProductAttribute و ProductAttributeValue، ProductAttributeAssignment و VariantAttributeValue برای تنوع. Category parent/self hierarchy. ساختار Author/ProductAuthor میراث اولیه؛ بدون حذف.
- ApplicationUser دارای FirstName/LastName/IsActive/RegisterDate، RefreshToken و Expiry فیلد legacy، TwoFactorCode/Expiry، ProfileImage و navigation RefreshTokens/OtpCodes/Orders/Reviews. ApplicationRole.DisplayName حداکثر ۱۰۰. RefreshToken از BaseEntity، UserId/Token/ExpiryDate/IsRevoked؛ ذخیره plaintext ریسک فاز دوم. BaseEntity و RowVersion mapping دقیق هر entity از repo خوانده شود؛ نه فرض اینکه همه دارای concurrency یکسان‌اند.
- Warehouse.Code unique، تنها یک Default با filtered index، default فعال و حذف نشده. WarehouseInventory: Stock>=0، ReservedStock>=0 و ReservedStock<=Stock؛ available=Stock-ReservedStock، حداقل/حداکثر و reorder/threshold غیرمنفی؛ AverageCostPrice/LastPurchasePrice غیرمنفی. رزرو و گردش دارای قیود و history مستقل. تغییر قیمت از موجودی جدا است.
- ProductPriceHistory: Old/New Price، DiscountedPrice، PriceScope، WarehouseInventoryId، ChangeType، IdempotencyKey، وضعیت فعال/غیرحذفی؛ قواعد scope ۱ عمومی، ۲ دارای inventory، ۳ بدون inventory؛ مبلغ decimal(18,2) مشاهده شده؛ تاریخچه با ثبت موفق از UI گزارش شده ولی رکورد SQL مستقل بررسی نشده. قید یکتایی پیش‌فرض تنوع در DB برای فاز دوم؛ منطق Controller و تست UI تأیید شده.
- AutomaticDiscountRules/States، SalesChannelPrices، WarehouseProductPrices. آستانه quantity/count باید صحیح مثبت، درصد <=100 با BaselineStock مثبت در migration مشاهده شده؛ قرارداد عددی enum واقعی را از سورس بخوان. Customer/CustomerAddresses/CustomerShoppingCarts/Items، Orders/OrderItems/OrderStatusHistories؛ وضعیت پرداخت و اطلاعات delivery از مدل واقعی بررسی شوند.

### نام قیود استخراج‌شده از Context ارسالی ۹ دسامبر
- `CK_Warehouses_Capacity`
- `CK_Warehouses_Latitude`
- `CK_Warehouses_Longitude`
- `CK_Warehouses_FulfillmentPriority`
- `CK_Warehouses_DisplayOrder`
- `CK_Warehouses_DefaultStatus`
- `CK_Warehouses_OperatingDates`
- `CK_WarehouseInventories_Stock`
- `CK_WarehouseInventories_ReservedStock`
- `CK_WarehouseInventories_AvailableStock`
- `CK_WarehouseInventories_MinimumStock`
- `CK_WarehouseInventories_MaximumStock`
- `CK_WarehouseInventories_ReorderPoint`
- `CK_WarehouseInventories_ReorderQuantity`
- `CK_WarehouseInventories_LowStockThreshold`
- `CK_WarehouseInventories_AverageCostPrice`
- `CK_WarehouseInventories_LastPurchasePrice`
- `CK_InventoryTransactions_StockBefore`
- `CK_InventoryTransactions_StockAfter`
- `CK_InventoryTransactions_ReservedBefore`
- `CK_InventoryTransactions_ReservedAfter`
- `CK_InventoryTransactions_StockBalance`
- `CK_InventoryTransactions_ReservedBalance`
- `CK_InventoryTransactions_ReservationBefore`
- `CK_InventoryTransactions_ReservationAfter`
- `CK_InventoryTransactions_NonZeroChange`
- `CK_InventoryTransactions_UnitCost`
- `CK_InventoryTransactions_AverageCostBefore`
- `CK_InventoryTransactions_AverageCostAfter`
- `CK_InventoryTransactions_ImmutableStatus`
- `CK_InventoryTransactions_SelfReversal`
- `CK_InventoryReservations_Quantity`
- `CK_InventoryReservations_Expiration`
- `CK_InventoryReservations_Status`
- `CK_InventoryReservations_RecordStatus`
- `CK_InventoryReservations_ExtendedAt`
- `CK_InventoryReservations_CompletionStatus`
- `CK_WarehouseProductPrices_Price`
- `CK_WarehouseProductPrices_DiscountedPrice`
- `CK_WarehouseProductPrices_CustomPrice`
- `CK_ProductPriceHistories_OldPrice`
- `CK_ProductPriceHistories_NewPrice`
- `CK_ProductPriceHistories_OldDiscountedPrice`
- `CK_ProductPriceHistories_NewDiscountedPrice`
- `CK_ProductPriceHistories_PriceScope`
- `CK_ProductPriceHistories_CustomPriceScope`
- `CK_ProductPriceHistories_ChangeType`
- `CK_ProductPriceHistories_IdempotencyKey`
- `CK_ProductPriceHistories_CustomPriceAmount`
- `CK_ProductPriceHistories_RecordStatus`
- `CK_ProductVariants_Price`
- `CK_ProductVariants_DiscountedPrice`

## عملیات Release
Backup دیتابیس و uploads و سورس پس از اجازه و با مقصد امن؛ restore verification در محیط جدا؛ SQL Backup audit تخصصی فاز دوم. هیچ delete/cleanup مستقیم برای SKU آزمایشی انجام نده. فقط UI و قواعد مصوب. تست تغییر داده صرفاً روی نمونه غیرعملیاتی تأییدشده.
