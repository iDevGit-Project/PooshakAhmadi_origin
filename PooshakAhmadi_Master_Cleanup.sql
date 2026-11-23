BEGIN TRANSACTION;
GO

DROP TABLE [AspNetRoleClaims];
GO

DROP TABLE [AspNetUserClaims];
GO

DROP TABLE [AspNetUserLogins];
GO

DROP TABLE [AspNetUserRoles];
GO

DROP TABLE [AspNetUserTokens];
GO

DROP TABLE [AutomaticDiscountStates];
GO

DROP TABLE [Banners];
GO

DROP TABLE [BlogPosts];
GO

DROP TABLE [CustomerAddresses];
GO

DROP TABLE [CustomerShoppingCartItems];
GO

DROP TABLE [DeveloperNotes];
GO

DROP TABLE [InventoryReservations];
GO

DROP TABLE [InventoryTransactions];
GO

DROP TABLE [OrderItems];
GO

DROP TABLE [OrderStatusHistories];
GO

DROP TABLE [OtpCodes];
GO

DROP TABLE [ProductAttributeAssignments];
GO

DROP TABLE [ProductAuthor];
GO

DROP TABLE [ProductFeatures];
GO

DROP TABLE [ProductImages];
GO

DROP TABLE [ProductPriceHistories];
GO

DROP TABLE [ProductReviews];
GO

DROP TABLE [RefreshTokens];
GO

DROP TABLE [SalesChannelPrices];
GO

DROP TABLE [SiteSettings];
GO

DROP TABLE [Sliders];
GO

DROP TABLE [SpecialOffers];
GO

DROP TABLE [VariantAttributeValues];
GO

DROP TABLE [WarehouseProductPrices];
GO

DROP TABLE [AspNetRoles];
GO

DROP TABLE [Orders];
GO

DROP TABLE [Author];
GO

DROP TABLE [AutomaticDiscountRules];
GO

DROP TABLE [ProductAttributeValues];
GO

DROP TABLE [WarehouseInventories];
GO

DROP TABLE [CustomerShoppingCarts];
GO

DROP TABLE [ProductAttributes];
GO

DROP TABLE [ProductVariants];
GO

DROP TABLE [Warehouses];
GO

DROP TABLE [Customers];
GO

DROP TABLE [Products];
GO

DROP TABLE [AspNetUsers];
GO

DROP TABLE [Brands];
GO

DROP TABLE [Categories];
GO

DELETE FROM [__EFMigrationsHistory]
WHERE [MigrationId] = N'20261123155141_MIG_Initial_PooshakAhmadi_14050902';
GO

COMMIT;
GO

