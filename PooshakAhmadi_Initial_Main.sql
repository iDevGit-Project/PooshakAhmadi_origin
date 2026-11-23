:ON ERROR EXIT

USE [DB_ShopPooshakAhmadi_Validation];
GO

SET XACT_ABORT ON;
GO

IF DB_NAME() <> N'DB_ShopPooshakAhmadi_Validation'
BEGIN
    THROW 51000, 'Incorrect target database.', 1;
END;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [AspNetRoles] (
    [Id] int NOT NULL IDENTITY,
    [DisplayName] nvarchar(100) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] int NOT NULL IDENTITY,
    [FirstName] nvarchar(max) NULL,
    [LastName] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [RegisterDate] datetime2 NOT NULL,
    [RefreshToken] nvarchar(max) NULL,
    [RefreshTokenExpiryTime] datetime2 NULL,
    [TwoFactorCode] nvarchar(max) NULL,
    [TwoFactorCodeExpiry] datetime2 NULL,
    [ProfileImage] nvarchar(max) NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Author] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Author] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Banners] (
    [Id] int NOT NULL IDENTITY,
    [ImageUrl] nvarchar(max) NULL,
    [LinkUrl] nvarchar(max) NULL,
    [Position] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Banners] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [BlogPosts] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(max) NULL,
    [ShortDescription] nvarchar(max) NULL,
    [Content] nvarchar(max) NULL,
    [ImageUrl] nvarchar(max) NULL,
    [PublishDate] datetime2 NOT NULL,
    [ViewCount] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_BlogPosts] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Brands] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Slug] nvarchar(250) NULL,
    [Description] nvarchar(2000) NULL,
    [LogoUrl] nvarchar(500) NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Brands] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Categories] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Name] nvarchar(200) NULL,
    [Slug] nvarchar(250) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [IconName] nvarchar(150) NULL,
    [ImageUrl] nvarchar(500) NULL,
    [DisplayOrder] int NOT NULL,
    [ParentId] int NULL,
    [ParentCategoryId] int NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Categories_Categories_ParentCategoryId] FOREIGN KEY ([ParentCategoryId]) REFERENCES [Categories] ([Id])
);
GO

CREATE TABLE [DeveloperNotes] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [CodeSnippet] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_DeveloperNotes] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ProductAttributes] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(150) NOT NULL,
    [Code] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [IsVariantAttribute] bit NOT NULL,
    [IsFilterable] bit NOT NULL,
    [IsVisibleOnProductPage] bit NOT NULL,
    [IsColorSwatch] bit NOT NULL,
    [AllowMultipleValues] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductAttributes] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [SiteSettings] (
    [Id] int NOT NULL IDENTITY,
    [SupportPhoneNumber] nvarchar(20) NULL,
    [DeveloperName] nvarchar(150) NULL,
    [StoreVersion] nvarchar(50) NULL,
    [StoreLogoPath] nvarchar(500) NULL,
    [EnamadImagePath] nvarchar(500) NULL,
    [SamandehiImagePath] nvarchar(500) NULL,
    [FestivalImagePath] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_SiteSettings] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Sliders] (
    [Id] int NOT NULL IDENTITY,
    [ImageUrl] nvarchar(max) NULL,
    [LinkUrl] nvarchar(max) NULL,
    [SortOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Sliders] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Warehouses] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(50) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [WarehouseType] int NOT NULL,
    [ManagerName] nvarchar(200) NULL,
    [PhoneNumber] nvarchar(20) NULL,
    [MobileNumber] nvarchar(20) NULL,
    [Email] nvarchar(250) NULL,
    [Country] nvarchar(100) NULL,
    [Province] nvarchar(100) NULL,
    [City] nvarchar(100) NULL,
    [Address] nvarchar(1000) NULL,
    [PostalCode] nvarchar(20) NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [Capacity] decimal(18,2) NULL,
    [CapacityUnit] int NOT NULL,
    [OperationalStatus] int NOT NULL,
    [IsDefault] bit NOT NULL,
    [AllowOnlineSales] bit NOT NULL,
    [AllowInStoreSales] bit NOT NULL,
    [AllowStockIn] bit NOT NULL,
    [AllowStockOut] bit NOT NULL,
    [AllowReservation] bit NOT NULL,
    [AllowTransferOut] bit NOT NULL,
    [AllowTransferIn] bit NOT NULL,
    [AllowReturns] bit NOT NULL,
    [AllowStockAdjustment] bit NOT NULL,
    [FulfillmentPriority] int NOT NULL,
    [DisplayOrder] int NOT NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [OpeningDate] datetime2 NULL,
    [ClosingDate] datetime2 NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Warehouses] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Warehouses_Capacity] CHECK ([Capacity] IS NULL OR [Capacity] >= 0),
    CONSTRAINT [CK_Warehouses_DefaultStatus] CHECK ([IsDefault] = 0 OR ([IsActive] = 1 AND [IsDeleted] = 0)),
    CONSTRAINT [CK_Warehouses_DisplayOrder] CHECK ([DisplayOrder] >= 0),
    CONSTRAINT [CK_Warehouses_FulfillmentPriority] CHECK ([FulfillmentPriority] >= 1),
    CONSTRAINT [CK_Warehouses_Latitude] CHECK ([Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90),
    CONSTRAINT [CK_Warehouses_Longitude] CHECK ([Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180),
    CONSTRAINT [CK_Warehouses_OperatingDates] CHECK ([ClosingDate] IS NULL OR [OpeningDate] IS NULL OR [ClosingDate] >= [OpeningDate])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] int NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Customers] (
    [Id] int NOT NULL IDENTITY,
    [CustomerCode] nvarchar(50) NOT NULL,
    [CustomerType] int NOT NULL,
    [UserId] int NULL,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Gender] int NOT NULL,
    [BirthDate] datetime2 NULL,
    [NationalCode] nvarchar(10) NULL,
    [MobileNumber] nvarchar(20) NULL,
    [PhoneNumber] nvarchar(20) NULL,
    [Email] nvarchar(250) NULL,
    [CompanyName] nvarchar(250) NULL,
    [CompanyNationalId] nvarchar(20) NULL,
    [EconomicCode] nvarchar(30) NULL,
    [LastOrderAt] datetime2 NULL,
    [AllowMarketingSms] bit NOT NULL,
    [AllowMarketingEmail] bit NOT NULL,
    [HolooCustomerCode] nvarchar(100) NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Customers] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Customers_Code] CHECK (LEN(LTRIM(RTRIM([CustomerCode]))) > 0),
    CONSTRAINT [CK_Customers_CompanyName] CHECK ([CustomerType] = 1 OR ([CompanyName] IS NOT NULL AND LEN(LTRIM(RTRIM([CompanyName]))) > 0)),
    CONSTRAINT [CK_Customers_Gender] CHECK ([Gender] IN (0, 1, 2)),
    CONSTRAINT [CK_Customers_Type] CHECK ([CustomerType] IN (1, 2)),
    CONSTRAINT [FK_Customers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [OtpCodes] (
    [Id] int NOT NULL IDENTITY,
    [MobileNumber] nvarchar(450) NULL,
    [Code] nvarchar(450) NULL,
    [ExpirationDate] datetime2 NOT NULL,
    [IsUsed] bit NOT NULL,
    [RequestCount] int NOT NULL,
    [UserId] int NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_OtpCodes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OtpCodes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);
GO

CREATE TABLE [RefreshTokens] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Token] nvarchar(max) NULL,
    [ExpiryDate] datetime2 NOT NULL,
    [IsRevoked] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Products] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(300) NOT NULL,
    [Slug] nvarchar(300) NOT NULL,
    [Description] nvarchar(max) NULL,
    [ShortDescription] nvarchar(1000) NULL,
    [ProductCode] nvarchar(100) NULL,
    [Price] decimal(18,2) NOT NULL,
    [DiscountedPrice] decimal(18,2) NULL,
    [Stock] int NOT NULL,
    [HasVariants] bit NOT NULL,
    [IsFeatured] bit NOT NULL,
    [IsNewArrival] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [ImageUrl] nvarchar(500) NULL,
    [MetaTitle] nvarchar(200) NULL,
    [MetaDescription] nvarchar(320) NULL,
    [MetaKeywords] nvarchar(500) NULL,
    [TableOfContents] nvarchar(max) NULL,
    [IsDigital] bit NOT NULL,
    [FileUrl] nvarchar(max) NULL,
    [BrandId] int NOT NULL,
    [CategoryId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Products_Brands_BrandId] FOREIGN KEY ([BrandId]) REFERENCES [Brands] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ProductAttributeValues] (
    [Id] int NOT NULL IDENTITY,
    [ProductAttributeId] int NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Code] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [HexColor] nvarchar(7) NULL,
    [ImageUrl] nvarchar(500) NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductAttributeValues] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_ProductAttributeValues_ProductAttributeId_Id] UNIQUE ([ProductAttributeId], [Id]),
    CONSTRAINT [FK_ProductAttributeValues_ProductAttributes_ProductAttributeId] FOREIGN KEY ([ProductAttributeId]) REFERENCES [ProductAttributes] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CustomerAddresses] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] int NOT NULL,
    [AddressType] int NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [IsDefault] bit NOT NULL,
    [RecipientFirstName] nvarchar(100) NOT NULL,
    [RecipientLastName] nvarchar(100) NOT NULL,
    [RecipientMobileNumber] nvarchar(20) NOT NULL,
    [Country] nvarchar(100) NOT NULL,
    [Province] nvarchar(100) NOT NULL,
    [City] nvarchar(100) NOT NULL,
    [District] nvarchar(100) NULL,
    [AddressLine] nvarchar(1000) NOT NULL,
    [BuildingNumber] nvarchar(20) NULL,
    [UnitNumber] nvarchar(20) NULL,
    [Floor] nvarchar(20) NULL,
    [PostalCode] nvarchar(10) NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [DeliveryInstructions] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_CustomerAddresses] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CustomerAddresses_Coordinates] CHECK (([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)),
    CONSTRAINT [CK_CustomerAddresses_Default] CHECK ([IsDefault] = 0 OR ([IsActive] = 1 AND [IsDeleted] = 0)),
    CONSTRAINT [CK_CustomerAddresses_Latitude] CHECK ([Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90),
    CONSTRAINT [CK_CustomerAddresses_Longitude] CHECK ([Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180),
    CONSTRAINT [CK_CustomerAddresses_Type] CHECK ([AddressType] IN (1, 2, 99)),
    CONSTRAINT [FK_CustomerAddresses_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CustomerShoppingCarts] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] int NULL,
    [GuestTokenHash] nvarchar(64) NULL,
    [Status] int NOT NULL,
    [SalesChannel] int NOT NULL,
    [LastActivityAt] datetime2 NOT NULL,
    [ConvertedAt] datetime2 NULL,
    [AbandonedAt] datetime2 NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_CustomerShoppingCarts] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CustomerShoppingCarts_Abandoned] CHECK (([Status] = 3 AND [AbandonedAt] IS NOT NULL) OR ([Status] <> 3 AND [AbandonedAt] IS NULL)),
    CONSTRAINT [CK_CustomerShoppingCarts_Converted] CHECK (([Status] = 2 AND [ConvertedAt] IS NOT NULL) OR ([Status] <> 2 AND [ConvertedAt] IS NULL)),
    CONSTRAINT [CK_CustomerShoppingCarts_Owner] CHECK (([CustomerId] IS NOT NULL AND [GuestTokenHash] IS NULL) OR ([CustomerId] IS NULL AND [GuestTokenHash] IS NOT NULL AND LEN([GuestTokenHash]) = 64)),
    CONSTRAINT [CK_CustomerShoppingCarts_SalesChannel] CHECK ([SalesChannel] IN (1, 2)),
    CONSTRAINT [CK_CustomerShoppingCarts_Status] CHECK ([Status] IN (1, 2, 3)),
    CONSTRAINT [FK_CustomerShoppingCarts_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ProductAuthor] (
    [ProductId] int NOT NULL,
    [AuthorId] int NOT NULL,
    [Id] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductAuthor] PRIMARY KEY ([ProductId], [AuthorId]),
    CONSTRAINT [FK_ProductAuthor_Author_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Author] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductAuthor_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ProductFeatures] (
    [Id] int NOT NULL IDENTITY,
    [ProductId] int NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Value] nvarchar(500) NOT NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductFeatures] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductFeatures_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ProductImages] (
    [Id] int NOT NULL IDENTITY,
    [ProductId] int NOT NULL,
    [ImageName] nvarchar(200) NOT NULL,
    [ImageUrl] nvarchar(max) NULL,
    [IsMain] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [FileSize] nvarchar(50) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductImages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductImages_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ProductReviews] (
    [Id] int NOT NULL IDENTITY,
    [Rating] int NOT NULL,
    [Comment] nvarchar(max) NULL,
    [CreateDate] datetime2 NOT NULL,
    [ProductId] int NOT NULL,
    [UserId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductReviews] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductReviews_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductReviews_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ProductVariants] (
    [Id] int NOT NULL IDENTITY,
    [ProductId] int NOT NULL,
    [SKU] nvarchar(100) NOT NULL,
    [Barcode] nvarchar(100) NULL,
    [Price] decimal(18,2) NOT NULL,
    [DiscountedPrice] decimal(18,2) NULL,
    [Stock] int NOT NULL,
    [ReservedStock] int NOT NULL,
    [LowStockThreshold] int NOT NULL,
    [IsDefault] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductVariants] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ProductVariants_DiscountedPrice] CHECK ([DiscountedPrice] IS NULL OR ([DiscountedPrice] >= 0 AND [DiscountedPrice] <= [Price])),
    CONSTRAINT [CK_ProductVariants_Price] CHECK ([Price] >= 0),
    CONSTRAINT [FK_ProductVariants_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [SpecialOffers] (
    [Id] int NOT NULL IDENTITY,
    [SpecialPrice] decimal(18,2) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NOT NULL,
    [ProductId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_SpecialOffers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SpecialOffers_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ProductAttributeAssignments] (
    [Id] int NOT NULL IDENTITY,
    [ProductId] int NOT NULL,
    [ProductAttributeId] int NOT NULL,
    [ProductAttributeValueId] int NOT NULL,
    [DisplayOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductAttributeAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductAttributeAssignments_ProductAttributeValues_ProductAttributeId_ProductAttributeValueId] FOREIGN KEY ([ProductAttributeId], [ProductAttributeValueId]) REFERENCES [ProductAttributeValues] ([ProductAttributeId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProductAttributeAssignments_ProductAttributes_ProductAttributeId] FOREIGN KEY ([ProductAttributeId]) REFERENCES [ProductAttributes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProductAttributeAssignments_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [OrderNumber] nvarchar(50) NOT NULL,
    [CheckoutOperationId] uniqueidentifier NOT NULL,
    [OrderDate] datetime2 NOT NULL,
    [CustomerId] int NULL,
    [UserId] int NULL,
    [CustomerShoppingCartId] int NULL,
    [WarehouseId] int NULL,
    [ReservationGroupId] uniqueidentifier NULL,
    [Status] int NOT NULL,
    [PaymentStatus] int NOT NULL,
    [IsPaid] bit NOT NULL,
    [PaidAt] datetime2 NULL,
    [SubtotalAmount] decimal(18,2) NOT NULL,
    [DiscountAmount] decimal(18,2) NOT NULL,
    [ShippingAmount] decimal(18,2) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [SalesChannel] int NOT NULL,
    [RecipientFullName] nvarchar(200) NOT NULL,
    [RecipientMobileNumber] nvarchar(20) NOT NULL,
    [ShippingCountry] nvarchar(100) NULL,
    [ShippingProvince] nvarchar(100) NOT NULL,
    [ShippingCity] nvarchar(100) NOT NULL,
    [ShippingAddressLine] nvarchar(1000) NOT NULL,
    [ShippingPostalCode] nvarchar(10) NULL,
    [TrackingCode] nvarchar(100) NULL,
    [ShippedAt] datetime2 NULL,
    [DeliveredAt] datetime2 NULL,
    [CancelledAt] datetime2 NULL,
    [CancellationReason] nvarchar(1000) NULL,
    [CustomerNote] nvarchar(2000) NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Orders_CheckoutOperationId] CHECK ([CheckoutOperationId] <> '00000000-0000-0000-0000-000000000000'),
    CONSTRAINT [CK_Orders_DiscountAmount] CHECK ([DiscountAmount] >= 0 AND [DiscountAmount] <= [SubtotalAmount]),
    CONSTRAINT [CK_Orders_OrderNumber] CHECK (LEN(LTRIM(RTRIM([OrderNumber]))) > 0),
    CONSTRAINT [CK_Orders_PaidConsistency] CHECK (([IsPaid] = 0 AND [PaidAt] IS NULL) OR ([IsPaid] = 1 AND [PaidAt] IS NOT NULL)),
    CONSTRAINT [CK_Orders_PaymentStatus] CHECK ([PaymentStatus] IN (1,2,3,4,5,6,7,8)),
    CONSTRAINT [CK_Orders_Recipient] CHECK (LEN(LTRIM(RTRIM([RecipientFullName]))) > 0 AND LEN(LTRIM(RTRIM([RecipientMobileNumber]))) > 0),
    CONSTRAINT [CK_Orders_ReservationGroup] CHECK ([ReservationGroupId] IS NULL OR [ReservationGroupId] <> '00000000-0000-0000-0000-000000000000'),
    CONSTRAINT [CK_Orders_SalesChannel] CHECK ([SalesChannel] IN (1,2)),
    CONSTRAINT [CK_Orders_ShippingAddress] CHECK (LEN(LTRIM(RTRIM([ShippingProvince]))) > 0 AND LEN(LTRIM(RTRIM([ShippingCity]))) > 0 AND LEN(LTRIM(RTRIM([ShippingAddressLine]))) > 0),
    CONSTRAINT [CK_Orders_ShippingAmount] CHECK ([ShippingAmount] >= 0),
    CONSTRAINT [CK_Orders_ShippingDates] CHECK ([DeliveredAt] IS NULL OR ([ShippedAt] IS NOT NULL AND [DeliveredAt] >= [ShippedAt])),
    CONSTRAINT [CK_Orders_Status] CHECK ([Status] IN (1,2,3,4,5,6,7,8,9)),
    CONSTRAINT [CK_Orders_SubtotalAmount] CHECK ([SubtotalAmount] >= 0),
    CONSTRAINT [CK_Orders_TotalAmount] CHECK ([TotalAmount] >= 0 AND [TotalAmount] = [SubtotalAmount] - [DiscountAmount] + [ShippingAmount]),
    CONSTRAINT [FK_Orders_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Orders_CustomerShoppingCarts_CustomerShoppingCartId] FOREIGN KEY ([CustomerShoppingCartId]) REFERENCES [CustomerShoppingCarts] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Orders_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Orders_Warehouses_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [AutomaticDiscountRules] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(50) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [Target] int NOT NULL,
    [CategoryId] int NULL,
    [BrandId] int NULL,
    [ProductId] int NULL,
    [ProductVariantId] int NULL,
    [InventoryScope] int NOT NULL,
    [WarehouseId] int NULL,
    [Condition] int NOT NULL,
    [ProductAttributeId] int NULL,
    [Threshold] decimal(18,2) NOT NULL,
    [BaselineStock] int NULL,
    [Action] int NOT NULL,
    [ActionValue] decimal(18,2) NULL,
    [AllowBelowCost] bit NOT NULL,
    [BelowCostApprovedByUserId] int NULL,
    [BelowCostApprovedAt] datetime2 NULL,
    [BelowCostApprovalFingerprint] nvarchar(64) NULL,
    [ReplenishmentPolicy] int NOT NULL,
    [Priority] int NOT NULL,
    [StartsAt] datetime2 NULL,
    [EndsAt] datetime2 NULL,
    [LastChangedByUserId] int NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_AutomaticDiscountRules] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AutoRules_Action] CHECK (([Action] IN (1, 5) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0 AND [ActionValue] < 100) OR ([Action] IN (2, 3) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0) OR ([Action] = 4 AND [ActionValue] IS NULL)),
    CONSTRAINT [CK_AutoRules_Approval] CHECK (([AllowBelowCost] = 0 AND [BelowCostApprovedByUserId] IS NULL AND [BelowCostApprovedAt] IS NULL AND [BelowCostApprovalFingerprint] IS NULL) OR ([AllowBelowCost] = 1 AND [BelowCostApprovedByUserId] IS NOT NULL AND [BelowCostApprovedAt] IS NOT NULL AND [BelowCostApprovalFingerprint] IS NOT NULL AND LEN([BelowCostApprovalFingerprint]) = 64)),
    CONSTRAINT [CK_AutoRules_Code] CHECK (LEN(LTRIM(RTRIM([Code]))) > 0),
    CONSTRAINT [CK_AutoRules_Condition] CHECK (([Condition] = 1 AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 2 AND [Target] <> 5 AND [ProductAttributeId] IS NOT NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 3 AND [Target] IN (4, 5) AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NOT NULL AND [BaselineStock] > 0 AND [Threshold] > 0 AND [Threshold] <= 100)),
    CONSTRAINT [CK_AutoRules_Dates] CHECK ([StartsAt] IS NULL OR [EndsAt] IS NULL OR [EndsAt] > [StartsAt]),
    CONSTRAINT [CK_AutoRules_InventoryScope] CHECK (([InventoryScope] = 1 AND [WarehouseId] IS NULL) OR ([InventoryScope] = 2 AND [WarehouseId] IS NOT NULL)),
    CONSTRAINT [CK_AutoRules_Policy] CHECK ([ReplenishmentPolicy] IN (1, 2) AND [Priority] >= 1),
    CONSTRAINT [CK_AutoRules_Target] CHECK (([Target] = 1 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 2 AND [CategoryId] IS NOT NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 3 AND [CategoryId] IS NULL AND [BrandId] IS NOT NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 4 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NOT NULL AND [ProductVariantId] IS NULL) OR ([Target] = 5 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NOT NULL)),
    CONSTRAINT [FK_AutomaticDiscountRules_AspNetUsers_BelowCostApprovedByUserId] FOREIGN KEY ([BelowCostApprovedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_AspNetUsers_LastChangedByUserId] FOREIGN KEY ([LastChangedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_Brands_BrandId] FOREIGN KEY ([BrandId]) REFERENCES [Brands] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_ProductAttributes_ProductAttributeId] FOREIGN KEY ([ProductAttributeId]) REFERENCES [ProductAttributes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountRules_Warehouses_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CustomerShoppingCartItems] (
    [Id] int NOT NULL IDENTITY,
    [CustomerShoppingCartId] int NOT NULL,
    [ProductVariantId] int NOT NULL,
    [Quantity] int NOT NULL,
    [AddedAt] datetime2 NOT NULL,
    [LastQuantityUpdateAt] datetime2 NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_CustomerShoppingCartItems] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CustomerShoppingCartItems_Quantity] CHECK ([Quantity] BETWEEN 1 AND 100),
    CONSTRAINT [FK_CustomerShoppingCartItems_CustomerShoppingCarts_CustomerShoppingCartId] FOREIGN KEY ([CustomerShoppingCartId]) REFERENCES [CustomerShoppingCarts] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CustomerShoppingCartItems_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [SalesChannelPrices] (
    [Id] int NOT NULL IDENTITY,
    [ProductVariantId] int NOT NULL,
    [Channel] int NOT NULL,
    [UseCustomPrice] bit NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [DiscountedPrice] decimal(18,2) NULL,
    [LastUpdatedByUserId] int NULL,
    [LastPriceUpdateAt] datetime2 NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_SalesChannelPrices] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_SalesChannelPrices_Channel] CHECK ([Channel] IN (1, 2)),
    CONSTRAINT [CK_SalesChannelPrices_CustomPrice] CHECK ([UseCustomPrice] = 0 OR [Price] > 0),
    CONSTRAINT [CK_SalesChannelPrices_Discount] CHECK ([DiscountedPrice] IS NULL OR ([DiscountedPrice] > 0 AND [DiscountedPrice] <= [Price])),
    CONSTRAINT [CK_SalesChannelPrices_Price] CHECK ([Price] >= 0),
    CONSTRAINT [FK_SalesChannelPrices_AspNetUsers_LastUpdatedByUserId] FOREIGN KEY ([LastUpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SalesChannelPrices_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [VariantAttributeValues] (
    [Id] int NOT NULL IDENTITY,
    [ProductVariantId] int NOT NULL,
    [ProductAttributeId] int NOT NULL,
    [ProductAttributeValueId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_VariantAttributeValues] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_VariantAttributeValues_ProductAttributeValues_ProductAttributeId_ProductAttributeValueId] FOREIGN KEY ([ProductAttributeId], [ProductAttributeValueId]) REFERENCES [ProductAttributeValues] ([ProductAttributeId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VariantAttributeValues_ProductAttributes_ProductAttributeId] FOREIGN KEY ([ProductAttributeId]) REFERENCES [ProductAttributes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VariantAttributeValues_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [WarehouseInventories] (
    [Id] int NOT NULL IDENTITY,
    [WarehouseId] int NOT NULL,
    [ProductVariantId] int NOT NULL,
    [Stock] int NOT NULL,
    [ReservedStock] int NOT NULL,
    [MinimumStock] int NOT NULL,
    [MaximumStock] int NULL,
    [ReorderPoint] int NOT NULL,
    [ReorderQuantity] int NOT NULL,
    [LowStockThreshold] int NOT NULL,
    [AverageCostPrice] decimal(18,2) NULL,
    [LastPurchasePrice] decimal(18,2) NULL,
    [ZoneCode] nvarchar(100) NULL,
    [AisleCode] nvarchar(100) NULL,
    [RackCode] nvarchar(100) NULL,
    [ShelfCode] nvarchar(100) NULL,
    [BinCode] nvarchar(100) NULL,
    [StorageLocationDescription] nvarchar(500) NULL,
    [LastStockInAt] datetime2 NULL,
    [LastStockOutAt] datetime2 NULL,
    [LastStocktakingAt] datetime2 NULL,
    [LastAdjustmentAt] datetime2 NULL,
    [LastCostUpdateAt] datetime2 NULL,
    [AllowReservation] bit NOT NULL,
    [AllowOnlineSales] bit NOT NULL,
    [AllowInStoreSales] bit NOT NULL,
    [EnableStockAlerts] bit NOT NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_WarehouseInventories] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_WarehouseInventories_Id_ProductVariantId] UNIQUE ([Id], [ProductVariantId]),
    CONSTRAINT [CK_WarehouseInventories_AvailableStock] CHECK ([ReservedStock] <= [Stock]),
    CONSTRAINT [CK_WarehouseInventories_AverageCostPrice] CHECK ([AverageCostPrice] IS NULL OR [AverageCostPrice] >= 0),
    CONSTRAINT [CK_WarehouseInventories_LastPurchasePrice] CHECK ([LastPurchasePrice] IS NULL OR [LastPurchasePrice] >= 0),
    CONSTRAINT [CK_WarehouseInventories_LowStockThreshold] CHECK ([LowStockThreshold] >= 0),
    CONSTRAINT [CK_WarehouseInventories_MaximumStock] CHECK ([MaximumStock] IS NULL OR [MaximumStock] >= [MinimumStock]),
    CONSTRAINT [CK_WarehouseInventories_MinimumStock] CHECK ([MinimumStock] >= 0),
    CONSTRAINT [CK_WarehouseInventories_ReorderPoint] CHECK ([ReorderPoint] >= 0),
    CONSTRAINT [CK_WarehouseInventories_ReorderQuantity] CHECK ([ReorderQuantity] >= 0),
    CONSTRAINT [CK_WarehouseInventories_ReservedStock] CHECK ([ReservedStock] >= 0),
    CONSTRAINT [CK_WarehouseInventories_Stock] CHECK ([Stock] >= 0),
    CONSTRAINT [FK_WarehouseInventories_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_WarehouseInventories_Warehouses_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [OrderStatusHistories] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [PreviousStatus] int NULL,
    [NewStatus] int NOT NULL,
    [ChangedAt] datetime2 NOT NULL,
    [ChangedByUserId] int NULL,
    [ChangedByUserName] nvarchar(200) NULL,
    [Reason] nvarchar(1000) NULL,
    [IsSystemGenerated] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_OrderStatusHistories] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_OrderStatusHistories_NewStatus] CHECK ([NewStatus] IN (1,2,3,4,5,6,7,8,9)),
    CONSTRAINT [CK_OrderStatusHistories_PreviousStatus] CHECK ([PreviousStatus] IS NULL OR [PreviousStatus] IN (1,2,3,4,5,6,7,8,9)),
    CONSTRAINT [CK_OrderStatusHistories_RecordStatus] CHECK ([IsDeleted] = 0 AND [IsActive] = 1),
    CONSTRAINT [FK_OrderStatusHistories_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [AutomaticDiscountStates] (
    [Id] int NOT NULL IDENTITY,
    [ProductVariantId] int NOT NULL,
    [WarehouseInventoryId] int NULL,
    [PriceScope] int NOT NULL,
    [AutomaticDiscountRuleId] int NOT NULL,
    [IsApplied] bit NOT NULL,
    [IsManuallySuppressed] bit NOT NULL,
    [BasePriceAtEvaluation] decimal(18,2) NOT NULL,
    [ManualDiscountedPriceAtEvaluation] decimal(18,2) NULL,
    [UsedCustomPriceAtEvaluation] bit NULL,
    [DecisionFingerprint] nvarchar(64) NULL,
    [AppliedRuleTitle] nvarchar(200) NULL,
    [AppliedApprovalUserId] int NULL,
    [AppliedApprovalAt] datetime2 NULL,
    [CostPriceAtEvaluation] decimal(18,2) NULL,
    [TriggerValue] decimal(18,2) NOT NULL,
    [AutomaticPrice] decimal(18,2) NULL,
    [EvaluatedAt] datetime2 NOT NULL,
    [AppliedAt] datetime2 NULL,
    [ReleasedAt] datetime2 NULL,
    [Reason] nvarchar(1000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_AutomaticDiscountStates] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AutoStates_Application] CHECK (([IsApplied] = 1 AND [IsManuallySuppressed] = 0 AND [AutomaticPrice] IS NOT NULL AND [AutomaticPrice] >= 0 AND [AutomaticPrice] < [BasePriceAtEvaluation] AND [AppliedAt] IS NOT NULL AND [ReleasedAt] IS NULL) OR ([IsApplied] = 0 AND [AutomaticPrice] IS NULL)),
    CONSTRAINT [CK_AutoStates_ApprovalSnapshot] CHECK (([AppliedApprovalUserId] IS NULL AND [AppliedApprovalAt] IS NULL) OR ([AppliedApprovalUserId] IS NOT NULL AND [AppliedApprovalAt] IS NOT NULL)),
    CONSTRAINT [CK_AutoStates_ManualDiscount] CHECK ([ManualDiscountedPriceAtEvaluation] IS NULL OR ([ManualDiscountedPriceAtEvaluation] >= 0 AND [ManualDiscountedPriceAtEvaluation] <= [BasePriceAtEvaluation])),
    CONSTRAINT [CK_AutoStates_RecordStatus] CHECK ([IsDeleted] = 0 AND [IsActive] = 1),
    CONSTRAINT [CK_AutoStates_Scope] CHECK (([PriceScope] = 1 AND [WarehouseInventoryId] IS NULL) OR ([PriceScope] = 2 AND [WarehouseInventoryId] IS NOT NULL)),
    CONSTRAINT [CK_AutoStates_Values] CHECK ([BasePriceAtEvaluation] >= 0 AND ([CostPriceAtEvaluation] IS NULL OR [CostPriceAtEvaluation] >= 0) AND [TriggerValue] >= 0),
    CONSTRAINT [FK_AutomaticDiscountStates_AutomaticDiscountRules_AutomaticDiscountRuleId] FOREIGN KEY ([AutomaticDiscountRuleId]) REFERENCES [AutomaticDiscountRules] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountStates_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AutomaticDiscountStates_WarehouseInventories_WarehouseInventoryId_ProductVariantId] FOREIGN KEY ([WarehouseInventoryId], [ProductVariantId]) REFERENCES [WarehouseInventories] ([Id], [ProductVariantId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [InventoryReservations] (
    [Id] int NOT NULL IDENTITY,
    [WarehouseInventoryId] int NOT NULL,
    [ReservationNumber] nvarchar(100) NOT NULL,
    [IdempotencyKey] nvarchar(150) NOT NULL,
    [ReservationGroupId] uniqueidentifier NULL,
    [ReferenceType] int NOT NULL,
    [ReferenceId] int NULL,
    [ReferenceNumber] nvarchar(150) NULL,
    [Quantity] int NOT NULL,
    [Status] int NOT NULL,
    [ReservedAt] datetime2 NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [CommittedAt] datetime2 NULL,
    [ReleasedAt] datetime2 NULL,
    [ExpiredAt] datetime2 NULL,
    [CancelledAt] datetime2 NULL,
    [LastExtendedAt] datetime2 NULL,
    [ReservedByUserId] int NULL,
    [ProductSKU] nvarchar(100) NOT NULL,
    [ProductTitle] nvarchar(300) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [CompletionReason] nvarchar(1000) NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_InventoryReservations] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_InventoryReservations_CompletionStatus] CHECK ((([Status] = 1 AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 2 AND [CommittedAt] IS NOT NULL AND [CommittedAt] >= [ReservedAt] AND [CommittedAt] < [ExpiresAt] AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 3 AND [ReleasedAt] IS NOT NULL AND [ReleasedAt] >= [ReservedAt] AND [CommittedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 4 AND [ExpiredAt] IS NOT NULL AND [ExpiredAt] >= [ExpiresAt] AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 5 AND [CancelledAt] IS NOT NULL AND [CancelledAt] >= [ReservedAt] AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL))),
    CONSTRAINT [CK_InventoryReservations_Expiration] CHECK ([ExpiresAt] > [ReservedAt]),
    CONSTRAINT [CK_InventoryReservations_ExtendedAt] CHECK ([LastExtendedAt] IS NULL OR ([LastExtendedAt] >= [ReservedAt] AND [LastExtendedAt] < [ExpiresAt])),
    CONSTRAINT [CK_InventoryReservations_Quantity] CHECK ([Quantity] > 0),
    CONSTRAINT [CK_InventoryReservations_RecordStatus] CHECK ([IsDeleted] = 0 AND [IsActive] = 1),
    CONSTRAINT [CK_InventoryReservations_Status] CHECK ([Status] IN (1, 2, 3, 4, 5)),
    CONSTRAINT [FK_InventoryReservations_AspNetUsers_ReservedByUserId] FOREIGN KEY ([ReservedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryReservations_WarehouseInventories_WarehouseInventoryId] FOREIGN KEY ([WarehouseInventoryId]) REFERENCES [WarehouseInventories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [InventoryTransactions] (
    [Id] int NOT NULL IDENTITY,
    [WarehouseInventoryId] int NOT NULL,
    [TransactionNumber] nvarchar(100) NOT NULL,
    [IdempotencyKey] nvarchar(150) NOT NULL,
    [OperationGroupId] uniqueidentifier NULL,
    [TransactionType] int NOT NULL,
    [TransactionDate] datetime2 NOT NULL,
    [StockBefore] int NOT NULL,
    [StockChange] int NOT NULL,
    [StockAfter] int NOT NULL,
    [ReservedStockBefore] int NOT NULL,
    [ReservedStockChange] int NOT NULL,
    [ReservedStockAfter] int NOT NULL,
    [UnitCost] decimal(18,2) NULL,
    [AverageCostBefore] decimal(18,2) NULL,
    [AverageCostAfter] decimal(18,2) NULL,
    [ReferenceType] int NOT NULL,
    [ReferenceId] int NULL,
    [ReferenceNumber] nvarchar(150) NULL,
    [ReversedTransactionId] int NULL,
    [PerformedByUserId] int NULL,
    [PerformedByUserName] nvarchar(250) NULL,
    [ProductSKU] nvarchar(100) NOT NULL,
    [ProductTitle] nvarchar(300) NOT NULL,
    [WarehouseCode] nvarchar(50) NOT NULL,
    [WarehouseTitle] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IpAddress] nvarchar(45) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_InventoryTransactions] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_InventoryTransactions_AverageCostAfter] CHECK ([AverageCostAfter] IS NULL OR [AverageCostAfter] >= 0),
    CONSTRAINT [CK_InventoryTransactions_AverageCostBefore] CHECK ([AverageCostBefore] IS NULL OR [AverageCostBefore] >= 0),
    CONSTRAINT [CK_InventoryTransactions_ImmutableStatus] CHECK ([IsDeleted] = 0 AND [IsActive] = 1),
    CONSTRAINT [CK_InventoryTransactions_NonZeroChange] CHECK ([StockChange] <> 0 OR [ReservedStockChange] <> 0),
    CONSTRAINT [CK_InventoryTransactions_ReservationAfter] CHECK ([ReservedStockAfter] <= [StockAfter]),
    CONSTRAINT [CK_InventoryTransactions_ReservationBefore] CHECK ([ReservedStockBefore] <= [StockBefore]),
    CONSTRAINT [CK_InventoryTransactions_ReservedAfter] CHECK ([ReservedStockAfter] >= 0),
    CONSTRAINT [CK_InventoryTransactions_ReservedBalance] CHECK ([ReservedStockAfter] = CAST([ReservedStockBefore] AS BIGINT) + [ReservedStockChange]),
    CONSTRAINT [CK_InventoryTransactions_ReservedBefore] CHECK ([ReservedStockBefore] >= 0),
    CONSTRAINT [CK_InventoryTransactions_SelfReversal] CHECK ([ReversedTransactionId] IS NULL OR [ReversedTransactionId] <> [Id]),
    CONSTRAINT [CK_InventoryTransactions_StockAfter] CHECK ([StockAfter] >= 0),
    CONSTRAINT [CK_InventoryTransactions_StockBalance] CHECK ([StockAfter] = CAST([StockBefore] AS BIGINT) + [StockChange]),
    CONSTRAINT [CK_InventoryTransactions_StockBefore] CHECK ([StockBefore] >= 0),
    CONSTRAINT [CK_InventoryTransactions_UnitCost] CHECK ([UnitCost] IS NULL OR [UnitCost] >= 0),
    CONSTRAINT [FK_InventoryTransactions_AspNetUsers_PerformedByUserId] FOREIGN KEY ([PerformedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryTransactions_InventoryTransactions_ReversedTransactionId] FOREIGN KEY ([ReversedTransactionId]) REFERENCES [InventoryTransactions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryTransactions_WarehouseInventories_WarehouseInventoryId] FOREIGN KEY ([WarehouseInventoryId]) REFERENCES [WarehouseInventories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [OrderItems] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [ProductId] int NOT NULL,
    [ProductVariantId] int NULL,
    [ProductTitle] nvarchar(250) NOT NULL,
    [SKU] nvarchar(100) NULL,
    [ColorTitle] nvarchar(100) NULL,
    [SizeTitle] nvarchar(100) NULL,
    [Quantity] int NOT NULL,
    [UnitListPrice] decimal(18,2) NOT NULL,
    [UnitDiscountAmount] decimal(18,2) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [LineSubtotal] decimal(18,2) NOT NULL,
    [LineDiscountAmount] decimal(18,2) NOT NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    [WarehouseInventoryId] int NULL,
    [InternalNotes] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_OrderItems_LineDiscountAmount] CHECK ([LineDiscountAmount] = [UnitDiscountAmount] * [Quantity]),
    CONSTRAINT [CK_OrderItems_LineSubtotal] CHECK ([LineSubtotal] = [UnitListPrice] * [Quantity]),
    CONSTRAINT [CK_OrderItems_LineTotal] CHECK ([LineTotal] = [Price] * [Quantity]),
    CONSTRAINT [CK_OrderItems_Price] CHECK ([Price] >= 0 AND [Price] = [UnitListPrice] - [UnitDiscountAmount]),
    CONSTRAINT [CK_OrderItems_ProductTitle] CHECK (LEN(LTRIM(RTRIM([ProductTitle]))) > 0),
    CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity] BETWEEN 1 AND 100),
    CONSTRAINT [CK_OrderItems_UnitDiscountAmount] CHECK ([UnitDiscountAmount] >= 0 AND [UnitDiscountAmount] <= [UnitListPrice]),
    CONSTRAINT [CK_OrderItems_UnitListPrice] CHECK ([UnitListPrice] >= 0),
    CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderItems_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderItems_WarehouseInventories_WarehouseInventoryId] FOREIGN KEY ([WarehouseInventoryId]) REFERENCES [WarehouseInventories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ProductPriceHistories] (
    [Id] int NOT NULL IDENTITY,
    [ProductVariantId] int NOT NULL,
    [WarehouseInventoryId] int NULL,
    [IdempotencyKey] nvarchar(150) NOT NULL,
    [OperationGroupId] uniqueidentifier NULL,
    [PriceScope] int NOT NULL,
    [Channel] int NULL,
    [ChangeType] int NOT NULL,
    [OldPrice] decimal(18,2) NULL,
    [OldDiscountedPrice] decimal(18,2) NULL,
    [NewPrice] decimal(18,2) NOT NULL,
    [NewDiscountedPrice] decimal(18,2) NULL,
    [OldUseCustomPrice] bit NULL,
    [NewUseCustomPrice] bit NULL,
    [AppliedPercentage] decimal(9,2) NULL,
    [AppliedAmount] decimal(18,2) NULL,
    [AutomaticDiscountRuleId] int NULL,
    [AutomaticDiscountRuleTitle] nvarchar(200) NULL,
    [OldAutomaticPrice] decimal(18,2) NULL,
    [NewAutomaticPrice] decimal(18,2) NULL,
    [OldResolvedPrice] decimal(18,2) NULL,
    [NewResolvedPrice] decimal(18,2) NULL,
    [AutomaticCostSnapshot] decimal(18,2) NULL,
    [AutomaticTriggerSnapshot] decimal(18,2) NULL,
    [BelowCostApprovalUserId] int NULL,
    [BelowCostApprovalAt] datetime2 NULL,
    [AutomaticBelowCostAllowed] bit NULL,
    [ChangedAt] datetime2 NOT NULL,
    [ChangedByUserId] int NULL,
    [ChangedByUserName] nvarchar(250) NULL,
    [ProductSKU] nvarchar(100) NOT NULL,
    [ProductTitle] nvarchar(300) NOT NULL,
    [WarehouseCode] nvarchar(50) NULL,
    [WarehouseTitle] nvarchar(200) NULL,
    [Reason] nvarchar(2000) NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IpAddress] nvarchar(45) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ProductPriceHistories] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_PriceHistories_Channel] CHECK (([PriceScope] IN (1, 2) AND [Channel] IS NULL) OR ([PriceScope] = 3 AND [Channel] IS NOT NULL AND [Channel] IN (1, 2))),
    CONSTRAINT [CK_PriceHistories_ChannelEvent] CHECK (([PriceScope] = 3 AND [ChangeType] IN (16,17,18)) OR ([PriceScope] IN (1,2) AND [ChangeType] NOT IN (16,17,18))),
    CONSTRAINT [CK_PriceHistory_AutomaticApproval] CHECK (([AutomaticBelowCostAllowed] = 1 AND [BelowCostApprovalUserId] IS NOT NULL AND [BelowCostApprovalAt] IS NOT NULL) OR (([AutomaticBelowCostAllowed] IS NULL OR [AutomaticBelowCostAllowed] = 0) AND [BelowCostApprovalUserId] IS NULL AND [BelowCostApprovalAt] IS NULL)),
    CONSTRAINT [CK_PriceHistory_AutomaticEvent] CHECK ([ChangeType] NOT IN (13, 14, 15) OR ([AutomaticDiscountRuleId] IS NOT NULL AND [AutomaticDiscountRuleTitle] IS NOT NULL AND [OldResolvedPrice] IS NOT NULL AND [NewResolvedPrice] IS NOT NULL AND (([ChangeType] = 13 AND [OldAutomaticPrice] IS NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 14 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 15 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NULL)))),
    CONSTRAINT [CK_PriceHistory_AutomaticValues] CHECK (([OldAutomaticPrice] IS NULL OR [OldAutomaticPrice] >= 0) AND ([NewAutomaticPrice] IS NULL OR [NewAutomaticPrice] >= 0) AND ([OldResolvedPrice] IS NULL OR [OldResolvedPrice] >= 0) AND ([NewResolvedPrice] IS NULL OR [NewResolvedPrice] >= 0) AND ([AutomaticCostSnapshot] IS NULL OR [AutomaticCostSnapshot] >= 0) AND ([AutomaticTriggerSnapshot] IS NULL OR [AutomaticTriggerSnapshot] >= 0)),
    CONSTRAINT [CK_ProductPriceHistories_ChangeType] CHECK ([ChangeType] IN (1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,99)),
    CONSTRAINT [CK_ProductPriceHistories_CustomPriceAmount] CHECK (([OldUseCustomPrice] IS NULL OR [OldUseCustomPrice] = 0 OR ([OldPrice] IS NOT NULL AND [OldPrice] > 0)) AND ([NewUseCustomPrice] IS NULL OR [NewUseCustomPrice] = 0 OR [NewPrice] > 0)),
    CONSTRAINT [CK_ProductPriceHistories_CustomPriceScope] CHECK (([PriceScope] = 1 AND [OldUseCustomPrice] IS NULL AND [NewUseCustomPrice] IS NULL) OR ([PriceScope] IN (2, 3) AND [NewUseCustomPrice] IS NOT NULL)),
    CONSTRAINT [CK_ProductPriceHistories_IdempotencyKey] CHECK (LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0),
    CONSTRAINT [CK_ProductPriceHistories_NewDiscountedPrice] CHECK ([NewDiscountedPrice] IS NULL OR ([NewDiscountedPrice] >= 0 AND [NewDiscountedPrice] <= [NewPrice])),
    CONSTRAINT [CK_ProductPriceHistories_NewPrice] CHECK ([NewPrice] >= 0),
    CONSTRAINT [CK_ProductPriceHistories_OldDiscountedPrice] CHECK ([OldDiscountedPrice] IS NULL OR ([OldPrice] IS NOT NULL AND [OldDiscountedPrice] >= 0 AND [OldDiscountedPrice] <= [OldPrice])),
    CONSTRAINT [CK_ProductPriceHistories_OldPrice] CHECK ([OldPrice] IS NULL OR [OldPrice] >= 0),
    CONSTRAINT [CK_ProductPriceHistories_PriceScope] CHECK (([PriceScope] = 1 AND [WarehouseInventoryId] IS NULL) OR ([PriceScope] = 2 AND [WarehouseInventoryId] IS NOT NULL) OR ([PriceScope] = 3 AND [WarehouseInventoryId] IS NULL)),
    CONSTRAINT [CK_ProductPriceHistories_RecordStatus] CHECK ([IsDeleted] = 0 AND [IsActive] = 1),
    CONSTRAINT [FK_ProductPriceHistories_AspNetUsers_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProductPriceHistories_AutomaticDiscountRules_AutomaticDiscountRuleId] FOREIGN KEY ([AutomaticDiscountRuleId]) REFERENCES [AutomaticDiscountRules] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProductPriceHistories_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [ProductVariants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProductPriceHistories_WarehouseInventories_WarehouseInventoryId_ProductVariantId] FOREIGN KEY ([WarehouseInventoryId], [ProductVariantId]) REFERENCES [WarehouseInventories] ([Id], [ProductVariantId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [WarehouseProductPrices] (
    [Id] int NOT NULL IDENTITY,
    [WarehouseInventoryId] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [DiscountedPrice] decimal(18,2) NULL,
    [UseCustomPrice] bit NOT NULL,
    [LastPriceUpdateAt] datetime2 NULL,
    [LastUpdatedByUserId] int NULL,
    [InternalNotes] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [IsDeleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [DeletedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_WarehouseProductPrices] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_WarehouseProductPrices_CustomPrice] CHECK ([UseCustomPrice] = 0 OR [Price] > 0),
    CONSTRAINT [CK_WarehouseProductPrices_DiscountedPrice] CHECK ([DiscountedPrice] IS NULL OR ([DiscountedPrice] >= 0 AND [DiscountedPrice] <= [Price])),
    CONSTRAINT [CK_WarehouseProductPrices_Price] CHECK ([Price] >= 0),
    CONSTRAINT [FK_WarehouseProductPrices_AspNetUsers_LastUpdatedByUserId] FOREIGN KEY ([LastUpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_WarehouseProductPrices_WarehouseInventories_WarehouseInventoryId] FOREIGN KEY ([WarehouseInventoryId]) REFERENCES [WarehouseInventories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE INDEX [IX_AutomaticDiscountRules_BelowCostApprovedByUserId] ON [AutomaticDiscountRules] ([BelowCostApprovedByUserId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_BrandId] ON [AutomaticDiscountRules] ([BrandId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_CategoryId] ON [AutomaticDiscountRules] ([CategoryId]);
GO

CREATE UNIQUE INDEX [IX_AutomaticDiscountRules_Code] ON [AutomaticDiscountRules] ([Code]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_IsDeleted_IsActive_Priority] ON [AutomaticDiscountRules] ([IsDeleted], [IsActive], [Priority]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_LastChangedByUserId] ON [AutomaticDiscountRules] ([LastChangedByUserId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_ProductAttributeId] ON [AutomaticDiscountRules] ([ProductAttributeId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_ProductId] ON [AutomaticDiscountRules] ([ProductId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_ProductVariantId] ON [AutomaticDiscountRules] ([ProductVariantId]);
GO

CREATE INDEX [IX_AutomaticDiscountRules_WarehouseId] ON [AutomaticDiscountRules] ([WarehouseId]);
GO

CREATE INDEX [IX_AutomaticDiscountStates_AutomaticDiscountRuleId_IsApplied] ON [AutomaticDiscountStates] ([AutomaticDiscountRuleId], [IsApplied]);
GO

CREATE INDEX [IX_AutomaticDiscountStates_WarehouseInventoryId_ProductVariantId] ON [AutomaticDiscountStates] ([WarehouseInventoryId], [ProductVariantId]);
GO

CREATE UNIQUE INDEX [UX_AutoStates_Global] ON [AutomaticDiscountStates] ([ProductVariantId]) WHERE [PriceScope] = 1;
GO

CREATE UNIQUE INDEX [UX_AutoStates_Warehouse] ON [AutomaticDiscountStates] ([WarehouseInventoryId]) WHERE [PriceScope] = 2;
GO

CREATE INDEX [IX_Categories_ParentCategoryId] ON [Categories] ([ParentCategoryId]);
GO

CREATE INDEX [IX_CustomerAddresses_CustomerId_IsDeleted_IsActive] ON [CustomerAddresses] ([CustomerId], [IsDeleted], [IsActive]);
GO

CREATE INDEX [IX_CustomerAddresses_Province_City] ON [CustomerAddresses] ([Province], [City]);
GO

CREATE UNIQUE INDEX [UX_CustomerAddresses_Default] ON [CustomerAddresses] ([CustomerId]) WHERE [IsDefault] = 1;
GO

CREATE INDEX [IX_Customers_Email] ON [Customers] ([Email]);
GO

CREATE INDEX [IX_Customers_IsDeleted_IsActive] ON [Customers] ([IsDeleted], [IsActive]);
GO

CREATE INDEX [IX_Customers_LastName_FirstName] ON [Customers] ([LastName], [FirstName]);
GO

CREATE INDEX [IX_Customers_MobileNumber] ON [Customers] ([MobileNumber]);
GO

CREATE INDEX [IX_Customers_NationalCode] ON [Customers] ([NationalCode]);
GO

CREATE UNIQUE INDEX [UX_Customers_CustomerCode] ON [Customers] ([CustomerCode]);
GO

CREATE UNIQUE INDEX [UX_Customers_HolooCustomerCode] ON [Customers] ([HolooCustomerCode]) WHERE [HolooCustomerCode] IS NOT NULL;
GO

CREATE UNIQUE INDEX [UX_Customers_UserId] ON [Customers] ([UserId]) WHERE [UserId] IS NOT NULL;
GO

CREATE INDEX [IX_CustomerShoppingCartItems_CustomerShoppingCartId_IsDeleted_IsActive] ON [CustomerShoppingCartItems] ([CustomerShoppingCartId], [IsDeleted], [IsActive]);
GO

CREATE INDEX [IX_CustomerShoppingCartItems_ProductVariantId] ON [CustomerShoppingCartItems] ([ProductVariantId]);
GO

CREATE UNIQUE INDEX [UX_CustomerShoppingCartItems_Cart_Variant] ON [CustomerShoppingCartItems] ([CustomerShoppingCartId], [ProductVariantId]);
GO

CREATE INDEX [IX_CustomerShoppingCarts_Status_LastActivityAt] ON [CustomerShoppingCarts] ([Status], [LastActivityAt]);
GO

CREATE UNIQUE INDEX [UX_CustomerShoppingCarts_ActiveCustomer] ON [CustomerShoppingCarts] ([CustomerId]) WHERE [CustomerId] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0;
GO

CREATE UNIQUE INDEX [UX_CustomerShoppingCarts_ActiveGuest] ON [CustomerShoppingCarts] ([GuestTokenHash]) WHERE [GuestTokenHash] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0;
GO

CREATE INDEX [IX_InventoryReservations_Expiration] ON [InventoryReservations] ([ExpiresAt]) WHERE [Status] = 1;
GO

CREATE INDEX [IX_InventoryReservations_Group] ON [InventoryReservations] ([ReservationGroupId]);
GO

CREATE INDEX [IX_InventoryReservations_InventoryStatus] ON [InventoryReservations] ([WarehouseInventoryId], [Status]);
GO

CREATE INDEX [IX_InventoryReservations_Reference] ON [InventoryReservations] ([ReferenceType], [ReferenceId]);
GO

CREATE INDEX [IX_InventoryReservations_ReservedByUserId] ON [InventoryReservations] ([ReservedByUserId]);
GO

CREATE UNIQUE INDEX [UX_InventoryReservations_IdempotencyKey] ON [InventoryReservations] ([IdempotencyKey]);
GO

CREATE UNIQUE INDEX [UX_InventoryReservations_Number] ON [InventoryReservations] ([ReservationNumber]);
GO

CREATE INDEX [IX_InventoryTransactions_InventoryHistory] ON [InventoryTransactions] ([WarehouseInventoryId], [TransactionDate], [Id]);
GO

CREATE INDEX [IX_InventoryTransactions_OperationGroup] ON [InventoryTransactions] ([OperationGroupId]);
GO

CREATE INDEX [IX_InventoryTransactions_PerformedByUserId] ON [InventoryTransactions] ([PerformedByUserId]);
GO

CREATE INDEX [IX_InventoryTransactions_Reference] ON [InventoryTransactions] ([ReferenceType], [ReferenceId]);
GO

CREATE INDEX [IX_InventoryTransactions_ReversedTransactionId] ON [InventoryTransactions] ([ReversedTransactionId]);
GO

CREATE INDEX [IX_InventoryTransactions_Type_Date] ON [InventoryTransactions] ([TransactionType], [TransactionDate]);
GO

CREATE UNIQUE INDEX [UX_InventoryTransactions_IdempotencyKey] ON [InventoryTransactions] ([IdempotencyKey]);
GO

CREATE UNIQUE INDEX [UX_InventoryTransactions_Number] ON [InventoryTransactions] ([TransactionNumber]);
GO

CREATE INDEX [IX_OrderItems_Order] ON [OrderItems] ([OrderId]);
GO

CREATE INDEX [IX_OrderItems_ProductId] ON [OrderItems] ([ProductId]);
GO

CREATE INDEX [IX_OrderItems_Variant] ON [OrderItems] ([ProductVariantId]);
GO

CREATE INDEX [IX_OrderItems_WarehouseInventory] ON [OrderItems] ([WarehouseInventoryId]);
GO

CREATE INDEX [IX_Orders_Customer_Date] ON [Orders] ([CustomerId], [OrderDate]);
GO

CREATE INDEX [IX_Orders_PaymentStatus_Date] ON [Orders] ([PaymentStatus], [OrderDate]);
GO

CREATE INDEX [IX_Orders_ShoppingCart] ON [Orders] ([CustomerShoppingCartId]);
GO

CREATE INDEX [IX_Orders_Status_Date] ON [Orders] ([Status], [OrderDate]);
GO

CREATE INDEX [IX_Orders_User_Date] ON [Orders] ([UserId], [OrderDate]);
GO

CREATE INDEX [IX_Orders_Warehouse_Status] ON [Orders] ([WarehouseId], [Status]);
GO

CREATE UNIQUE INDEX [UX_Orders_CheckoutOperationId] ON [Orders] ([CheckoutOperationId]);
GO

CREATE UNIQUE INDEX [UX_Orders_OrderNumber] ON [Orders] ([OrderNumber]);
GO

CREATE UNIQUE INDEX [UX_Orders_ReservationGroupId] ON [Orders] ([ReservationGroupId]) WHERE [ReservationGroupId] IS NOT NULL;
GO

CREATE INDEX [IX_OrderStatusHistories_Order_Date] ON [OrderStatusHistories] ([OrderId], [ChangedAt], [Id]);
GO

CREATE INDEX [IX_OrderStatusHistories_System_Date] ON [OrderStatusHistories] ([IsSystemGenerated], [ChangedAt]);
GO

CREATE INDEX [IX_OtpCodes_MobileNumber_Code_IsUsed] ON [OtpCodes] ([MobileNumber], [Code], [IsUsed]);
GO

CREATE INDEX [IX_OtpCodes_UserId] ON [OtpCodes] ([UserId]);
GO

CREATE INDEX [IX_ProductAttributeAssignments_ProductAttributeId_ProductAttributeValueId] ON [ProductAttributeAssignments] ([ProductAttributeId], [ProductAttributeValueId]);
GO

CREATE INDEX [IX_ProductAttributeAssignments_ProductAttributeValueId_IsDeleted_IsActive_ProductId] ON [ProductAttributeAssignments] ([ProductAttributeValueId], [IsDeleted], [IsActive], [ProductId]);
GO

CREATE INDEX [IX_ProductAttributeAssignments_ProductId_ProductAttributeId_IsDeleted_IsActive] ON [ProductAttributeAssignments] ([ProductId], [ProductAttributeId], [IsDeleted], [IsActive]);
GO

CREATE UNIQUE INDEX [IX_ProductAttributeAssignments_ProductId_ProductAttributeId_ProductAttributeValueId] ON [ProductAttributeAssignments] ([ProductId], [ProductAttributeId], [ProductAttributeValueId]);
GO

CREATE UNIQUE INDEX [IX_ProductAttributes_Code] ON [ProductAttributes] ([Code]);
GO

CREATE INDEX [IX_ProductAttributes_IsFilterable_IsActive_IsDeleted] ON [ProductAttributes] ([IsFilterable], [IsActive], [IsDeleted]);
GO

CREATE UNIQUE INDEX [IX_ProductAttributeValues_ProductAttributeId_Code] ON [ProductAttributeValues] ([ProductAttributeId], [Code]);
GO

CREATE INDEX [IX_ProductAttributeValues_ProductAttributeId_IsActive_IsDeleted] ON [ProductAttributeValues] ([ProductAttributeId], [IsActive], [IsDeleted]);
GO

CREATE INDEX [IX_ProductAuthor_AuthorId] ON [ProductAuthor] ([AuthorId]);
GO

CREATE INDEX [IX_ProductFeatures_ProductId] ON [ProductFeatures] ([ProductId]);
GO

CREATE INDEX [IX_ProductImages_ProductId] ON [ProductImages] ([ProductId]);
GO

CREATE INDEX [IX_PriceHistories_SalesChannel] ON [ProductPriceHistories] ([ProductVariantId], [Channel], [ChangedAt]);
GO

CREATE INDEX [IX_ProductPriceHistories_AutomaticDiscountRuleId] ON [ProductPriceHistories] ([AutomaticDiscountRuleId]);
GO

CREATE INDEX [IX_ProductPriceHistories_ChangedByUserId] ON [ProductPriceHistories] ([ChangedByUserId]);
GO

CREATE INDEX [IX_ProductPriceHistories_OperationGroup] ON [ProductPriceHistories] ([OperationGroupId]);
GO

CREATE INDEX [IX_ProductPriceHistories_Variant_Date] ON [ProductPriceHistories] ([ProductVariantId], [ChangedAt], [Id]);
GO

CREATE INDEX [IX_ProductPriceHistories_Warehouse_Date] ON [ProductPriceHistories] ([WarehouseInventoryId], [ChangedAt]);
GO

CREATE INDEX [IX_ProductPriceHistories_WarehouseInventoryId_ProductVariantId] ON [ProductPriceHistories] ([WarehouseInventoryId], [ProductVariantId]);
GO

CREATE UNIQUE INDEX [UX_ProductPriceHistories_IdempotencyKey] ON [ProductPriceHistories] ([IdempotencyKey]);
GO

CREATE INDEX [IX_ProductReviews_ProductId] ON [ProductReviews] ([ProductId]);
GO

CREATE INDEX [IX_ProductReviews_UserId] ON [ProductReviews] ([UserId]);
GO

CREATE INDEX [IX_Products_BrandId] ON [Products] ([BrandId]);
GO

CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);
GO

CREATE INDEX [IX_ProductVariants_ProductId_IsDeleted_IsActive] ON [ProductVariants] ([ProductId], [IsDeleted], [IsActive]);
GO

CREATE UNIQUE INDEX [IX_ProductVariants_SKU] ON [ProductVariants] ([SKU]);
GO

CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
GO

CREATE INDEX [IX_SalesChannelPrices_Channel_IsActive_IsDeleted_UseCustomPrice] ON [SalesChannelPrices] ([Channel], [IsActive], [IsDeleted], [UseCustomPrice]);
GO

CREATE INDEX [IX_SalesChannelPrices_LastUpdatedByUserId] ON [SalesChannelPrices] ([LastUpdatedByUserId]);
GO

CREATE UNIQUE INDEX [UX_SalesChannelPrices_Variant_Channel] ON [SalesChannelPrices] ([ProductVariantId], [Channel]);
GO

CREATE UNIQUE INDEX [IX_SpecialOffers_ProductId] ON [SpecialOffers] ([ProductId]);
GO

CREATE INDEX [IX_VariantAttributeValues_ProductAttributeId_ProductAttributeValueId] ON [VariantAttributeValues] ([ProductAttributeId], [ProductAttributeValueId]);
GO

CREATE INDEX [IX_VariantAttributeValues_ProductAttributeValueId_ProductVariantId] ON [VariantAttributeValues] ([ProductAttributeValueId], [ProductVariantId]);
GO

CREATE UNIQUE INDEX [IX_VariantAttributeValues_ProductVariantId_ProductAttributeId] ON [VariantAttributeValues] ([ProductVariantId], [ProductAttributeId]) WHERE [IsDeleted] = 0;
GO

CREATE INDEX [IX_WarehouseInventories_OnlineSales] ON [WarehouseInventories] ([WarehouseId], [IsDeleted], [IsActive], [AllowOnlineSales]);
GO

CREATE INDEX [IX_WarehouseInventories_ProductVariant] ON [WarehouseInventories] ([ProductVariantId], [IsDeleted], [IsActive]);
GO

CREATE INDEX [IX_WarehouseInventories_StorageLocation] ON [WarehouseInventories] ([WarehouseId], [ZoneCode], [RackCode]);
GO

CREATE UNIQUE INDEX [UX_WarehouseInventories_Warehouse_Variant] ON [WarehouseInventories] ([WarehouseId], [ProductVariantId]);
GO

CREATE INDEX [IX_WarehouseProductPrices_LastUpdatedByUserId] ON [WarehouseProductPrices] ([LastUpdatedByUserId]);
GO

CREATE UNIQUE INDEX [UX_WarehouseProductPrices_Inventory] ON [WarehouseProductPrices] ([WarehouseInventoryId]);
GO

CREATE INDEX [IX_Warehouses_Location] ON [Warehouses] ([Province], [City]);
GO

CREATE INDEX [IX_Warehouses_OnlineFulfillment] ON [Warehouses] ([IsDeleted], [IsActive], [AllowOnlineSales], [OperationalStatus], [FulfillmentPriority]);
GO

CREATE UNIQUE INDEX [UX_Warehouses_Code] ON [Warehouses] ([Code]);
GO

CREATE UNIQUE INDEX [UX_Warehouses_Default] ON [Warehouses] ([IsDefault]) WHERE [IsDefault] = 1;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261123155141_MIG_Initial_PooshakAhmadi_14050902', N'8.0.20');
GO

COMMIT;
GO

