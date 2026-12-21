<div dir="rtl" lang="fa">

# ساختار پایگاه داده و سوابق تغییرات

## حفاظت و راه‌اندازی
در نسخهٔ ارسالی `Program.cs`، هنگام راه‌اندازی، نام پایگاه داده، امکان اتصال و مهاجرت‌های اعمال‌نشده کنترل می‌شوند. درج دادهٔ اولیه به فعال بودن `DatabaseInitialization:EnableInitialSeeding` وابسته است. گزارش پیشین تنظیمات محلی، غیرفعال بودن آن را نشان می‌دهد.

در ثبت `6d460e8`، کلاس `ApplicationDbContext` در `Gbook.Domain/Context/ApplicationDbContext.cs` قرار دارد. در پوشهٔ `Gbook.Domain/Migrations`، فایل `20261123155141_MIG_Initial_PooshakAhmadi_14050902.cs`، فایل طراحی متناظر و `ApplicationDbContextModelSnapshot.cs` ثبت شده‌اند.

منابع انتقال از `MIG_AddPooshakAhmadiCommerceModules_14050902` نیز نام می‌برند. فایل مستقلی با این نام در فهرست Git فعلی یافت نشد. وضعیت اعمال تغییرات در پایگاه دادهٔ زنده `Unknown` است. در این بازبینی اتصالی به پایگاه داده برقرار نشد.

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

## پشتیبان و بازیابی نسخهٔ نمایشی

کنترل پشتیبان با `CHECKSUM` و `VERIFYONLY` در ۲۱ آذر گزارش شد. بازیابی واقعی در محیط جداگانه تأیید نشده است. پوشش آخرین تغییرات کد و فایل‌های بارگذاری‌شده را طبق `DEMO-04` بررسی کنید. بازیابی، اجرای مهاجرت یا تغییر داده فقط با مجوز انجام شود.

</div>
