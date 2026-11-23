using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PooshakAhmadi.Domain.Migrations
{
    /// <inheritdoc />
    public partial class MIG_Initial_PooshakAhmadi_14050902 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirstName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RegisterDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RefreshTokenExpiryTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TwoFactorCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TwoFactorCodeExpiry = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProfileImage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Author",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Author", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Banners",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LinkUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Position = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Banners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BlogPosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ShortDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublishDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ViewCount = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlogPosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Brands",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brands", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Slug = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IconName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    ParentCategoryId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_Categories_ParentCategoryId",
                        column: x => x.ParentCategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DeveloperNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CodeSnippet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeveloperNotes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductAttributes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsVariantAttribute = table.Column<bool>(type: "bit", nullable: false),
                    IsFilterable = table.Column<bool>(type: "bit", nullable: false),
                    IsVisibleOnProductPage = table.Column<bool>(type: "bit", nullable: false),
                    IsColorSwatch = table.Column<bool>(type: "bit", nullable: false),
                    AllowMultipleValues = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAttributes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SiteSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupportPhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DeveloperName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StoreVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StoreLogoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EnamadImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SamandehiImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FestivalImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sliders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LinkUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sliders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Warehouses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WarehouseType = table.Column<int>(type: "int", nullable: false),
                    ManagerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MobileNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Province = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Capacity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CapacityUnit = table.Column<int>(type: "int", nullable: false),
                    OperationalStatus = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    AllowOnlineSales = table.Column<bool>(type: "bit", nullable: false),
                    AllowInStoreSales = table.Column<bool>(type: "bit", nullable: false),
                    AllowStockIn = table.Column<bool>(type: "bit", nullable: false),
                    AllowStockOut = table.Column<bool>(type: "bit", nullable: false),
                    AllowReservation = table.Column<bool>(type: "bit", nullable: false),
                    AllowTransferOut = table.Column<bool>(type: "bit", nullable: false),
                    AllowTransferIn = table.Column<bool>(type: "bit", nullable: false),
                    AllowReturns = table.Column<bool>(type: "bit", nullable: false),
                    AllowStockAdjustment = table.Column<bool>(type: "bit", nullable: false),
                    FulfillmentPriority = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OpeningDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosingDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Warehouses", x => x.Id);
                    table.CheckConstraint("CK_Warehouses_Capacity", "[Capacity] IS NULL OR [Capacity] >= 0");
                    table.CheckConstraint("CK_Warehouses_DefaultStatus", "[IsDefault] = 0 OR ([IsActive] = 1 AND [IsDeleted] = 0)");
                    table.CheckConstraint("CK_Warehouses_DisplayOrder", "[DisplayOrder] >= 0");
                    table.CheckConstraint("CK_Warehouses_FulfillmentPriority", "[FulfillmentPriority] >= 1");
                    table.CheckConstraint("CK_Warehouses_Latitude", "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_Warehouses_Longitude", "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_Warehouses_OperatingDates", "[ClosingDate] IS NULL OR [OpeningDate] IS NULL OR [ClosingDate] >= [OpeningDate]");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerType = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Gender = table.Column<int>(type: "int", nullable: false),
                    BirthDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NationalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    MobileNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CompanyName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CompanyNationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EconomicCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    LastOrderAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AllowMarketingSms = table.Column<bool>(type: "bit", nullable: false),
                    AllowMarketingEmail = table.Column<bool>(type: "bit", nullable: false),
                    HolooCustomerCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customers_Code", "LEN(LTRIM(RTRIM([CustomerCode]))) > 0");
                    table.CheckConstraint("CK_Customers_CompanyName", "[CustomerType] = 1 OR ([CompanyName] IS NOT NULL AND LEN(LTRIM(RTRIM([CompanyName]))) > 0)");
                    table.CheckConstraint("CK_Customers_Gender", "[Gender] IN (0, 1, 2)");
                    table.CheckConstraint("CK_Customers_Type", "[CustomerType] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_Customers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OtpCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MobileNumber = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ExpirationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false),
                    RequestCount = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OtpCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OtpCodes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ShortDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ProductCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    HasVariants = table.Column<bool>(type: "bit", nullable: false),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false),
                    IsNewArrival = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MetaTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MetaDescription = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    MetaKeywords = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TableOfContents = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDigital = table.Column<bool>(type: "bit", nullable: false),
                    FileUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BrandId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductAttributeValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductAttributeId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    HexColor = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAttributeValues", x => x.Id);
                    table.UniqueConstraint("AK_ProductAttributeValues_ProductAttributeId_Id", x => new { x.ProductAttributeId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductAttributeValues_ProductAttributes_ProductAttributeId",
                        column: x => x.ProductAttributeId,
                        principalTable: "ProductAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAddresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    AddressType = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    RecipientFirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecipientLastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecipientMobileNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Province = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    District = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AddressLine = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    BuildingNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    UnitNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Floor = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    DeliveryInstructions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAddresses", x => x.Id);
                    table.CheckConstraint("CK_CustomerAddresses_Coordinates", "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)");
                    table.CheckConstraint("CK_CustomerAddresses_Default", "[IsDefault] = 0 OR ([IsActive] = 1 AND [IsDeleted] = 0)");
                    table.CheckConstraint("CK_CustomerAddresses_Latitude", "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_CustomerAddresses_Longitude", "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_CustomerAddresses_Type", "[AddressType] IN (1, 2, 99)");
                    table.ForeignKey(
                        name: "FK_CustomerAddresses_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerShoppingCarts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    GuestTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SalesChannel = table.Column<int>(type: "int", nullable: false),
                    LastActivityAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConvertedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AbandonedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerShoppingCarts", x => x.Id);
                    table.CheckConstraint("CK_CustomerShoppingCarts_Abandoned", "([Status] = 3 AND [AbandonedAt] IS NOT NULL) OR ([Status] <> 3 AND [AbandonedAt] IS NULL)");
                    table.CheckConstraint("CK_CustomerShoppingCarts_Converted", "([Status] = 2 AND [ConvertedAt] IS NOT NULL) OR ([Status] <> 2 AND [ConvertedAt] IS NULL)");
                    table.CheckConstraint("CK_CustomerShoppingCarts_Owner", "([CustomerId] IS NOT NULL AND [GuestTokenHash] IS NULL) OR ([CustomerId] IS NULL AND [GuestTokenHash] IS NOT NULL AND LEN([GuestTokenHash]) = 64)");
                    table.CheckConstraint("CK_CustomerShoppingCarts_SalesChannel", "[SalesChannel] IN (1, 2)");
                    table.CheckConstraint("CK_CustomerShoppingCarts_Status", "[Status] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_CustomerShoppingCarts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductAuthor",
                columns: table => new
                {
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    AuthorId = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAuthor", x => new { x.ProductId, x.AuthorId });
                    table.ForeignKey(
                        name: "FK_ProductAuthor_Author_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Author",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductAuthor_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductFeatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductFeatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductFeatures_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ImageName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsMain = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    FileSize = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductImages_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductReviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductReviews_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductVariants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Barcode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    ReservedStock = table.Column<int>(type: "int", nullable: false),
                    LowStockThreshold = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductVariants", x => x.Id);
                    table.CheckConstraint("CK_ProductVariants_DiscountedPrice", "[DiscountedPrice] IS NULL OR ([DiscountedPrice] >= 0 AND [DiscountedPrice] <= [Price])");
                    table.CheckConstraint("CK_ProductVariants_Price", "[Price] >= 0");
                    table.ForeignKey(
                        name: "FK_ProductVariants_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SpecialOffers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SpecialPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecialOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecialOffers_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductAttributeAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ProductAttributeId = table.Column<int>(type: "int", nullable: false),
                    ProductAttributeValueId = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAttributeAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductAttributeAssignments_ProductAttributeValues_ProductAttributeId_ProductAttributeValueId",
                        columns: x => new { x.ProductAttributeId, x.ProductAttributeValueId },
                        principalTable: "ProductAttributeValues",
                        principalColumns: new[] { "ProductAttributeId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductAttributeAssignments_ProductAttributes_ProductAttributeId",
                        column: x => x.ProductAttributeId,
                        principalTable: "ProductAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductAttributeAssignments_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CheckoutOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    CustomerShoppingCartId = table.Column<int>(type: "int", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    ReservationGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PaymentStatus = table.Column<int>(type: "int", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubtotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ShippingAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SalesChannel = table.Column<int>(type: "int", nullable: false),
                    RecipientFullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RecipientMobileNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ShippingCountry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ShippingProvince = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShippingCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShippingAddressLine = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ShippingPostalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    TrackingCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ShippedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CustomerNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.CheckConstraint("CK_Orders_CheckoutOperationId", "[CheckoutOperationId] <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_Orders_DiscountAmount", "[DiscountAmount] >= 0 AND [DiscountAmount] <= [SubtotalAmount]");
                    table.CheckConstraint("CK_Orders_OrderNumber", "LEN(LTRIM(RTRIM([OrderNumber]))) > 0");
                    table.CheckConstraint("CK_Orders_PaidConsistency", "([IsPaid] = 0 AND [PaidAt] IS NULL) OR ([IsPaid] = 1 AND [PaidAt] IS NOT NULL)");
                    table.CheckConstraint("CK_Orders_PaymentStatus", "[PaymentStatus] IN (1,2,3,4,5,6,7,8)");
                    table.CheckConstraint("CK_Orders_Recipient", "LEN(LTRIM(RTRIM([RecipientFullName]))) > 0 AND LEN(LTRIM(RTRIM([RecipientMobileNumber]))) > 0");
                    table.CheckConstraint("CK_Orders_ReservationGroup", "[ReservationGroupId] IS NULL OR [ReservationGroupId] <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_Orders_SalesChannel", "[SalesChannel] IN (1,2)");
                    table.CheckConstraint("CK_Orders_ShippingAddress", "LEN(LTRIM(RTRIM([ShippingProvince]))) > 0 AND LEN(LTRIM(RTRIM([ShippingCity]))) > 0 AND LEN(LTRIM(RTRIM([ShippingAddressLine]))) > 0");
                    table.CheckConstraint("CK_Orders_ShippingAmount", "[ShippingAmount] >= 0");
                    table.CheckConstraint("CK_Orders_ShippingDates", "[DeliveredAt] IS NULL OR ([ShippedAt] IS NOT NULL AND [DeliveredAt] >= [ShippedAt])");
                    table.CheckConstraint("CK_Orders_Status", "[Status] IN (1,2,3,4,5,6,7,8,9)");
                    table.CheckConstraint("CK_Orders_SubtotalAmount", "[SubtotalAmount] >= 0");
                    table.CheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] >= 0 AND [TotalAmount] = [SubtotalAmount] - [DiscountAmount] + [ShippingAmount]");
                    table.ForeignKey(
                        name: "FK_Orders_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_CustomerShoppingCarts_CustomerShoppingCartId",
                        column: x => x.CustomerShoppingCartId,
                        principalTable: "CustomerShoppingCarts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AutomaticDiscountRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Target = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    BrandId = table.Column<int>(type: "int", nullable: true),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    ProductVariantId = table.Column<int>(type: "int", nullable: true),
                    InventoryScope = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    Condition = table.Column<int>(type: "int", nullable: false),
                    ProductAttributeId = table.Column<int>(type: "int", nullable: true),
                    Threshold = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BaselineStock = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    ActionValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AllowBelowCost = table.Column<bool>(type: "bit", nullable: false),
                    BelowCostApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    BelowCostApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BelowCostApprovalFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReplenishmentPolicy = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastChangedByUserId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomaticDiscountRules", x => x.Id);
                    table.CheckConstraint("CK_AutoRules_Action", "([Action] IN (1, 5) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0 AND [ActionValue] < 100) OR ([Action] IN (2, 3) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0) OR ([Action] = 4 AND [ActionValue] IS NULL)");
                    table.CheckConstraint("CK_AutoRules_Approval", "([AllowBelowCost] = 0 AND [BelowCostApprovedByUserId] IS NULL AND [BelowCostApprovedAt] IS NULL AND [BelowCostApprovalFingerprint] IS NULL) OR ([AllowBelowCost] = 1 AND [BelowCostApprovedByUserId] IS NOT NULL AND [BelowCostApprovedAt] IS NOT NULL AND [BelowCostApprovalFingerprint] IS NOT NULL AND LEN([BelowCostApprovalFingerprint]) = 64)");
                    table.CheckConstraint("CK_AutoRules_Code", "LEN(LTRIM(RTRIM([Code]))) > 0");
                    table.CheckConstraint("CK_AutoRules_Condition", "([Condition] = 1 AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 2 AND [Target] <> 5 AND [ProductAttributeId] IS NOT NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 3 AND [Target] IN (4, 5) AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NOT NULL AND [BaselineStock] > 0 AND [Threshold] > 0 AND [Threshold] <= 100)");
                    table.CheckConstraint("CK_AutoRules_Dates", "[StartsAt] IS NULL OR [EndsAt] IS NULL OR [EndsAt] > [StartsAt]");
                    table.CheckConstraint("CK_AutoRules_InventoryScope", "([InventoryScope] = 1 AND [WarehouseId] IS NULL) OR ([InventoryScope] = 2 AND [WarehouseId] IS NOT NULL)");
                    table.CheckConstraint("CK_AutoRules_Policy", "[ReplenishmentPolicy] IN (1, 2) AND [Priority] >= 1");
                    table.CheckConstraint("CK_AutoRules_Target", "([Target] = 1 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 2 AND [CategoryId] IS NOT NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 3 AND [CategoryId] IS NULL AND [BrandId] IS NOT NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 4 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NOT NULL AND [ProductVariantId] IS NULL) OR ([Target] = 5 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_AspNetUsers_BelowCostApprovedByUserId",
                        column: x => x.BelowCostApprovedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_AspNetUsers_LastChangedByUserId",
                        column: x => x.LastChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_ProductAttributes_ProductAttributeId",
                        column: x => x.ProductAttributeId,
                        principalTable: "ProductAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountRules_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerShoppingCartItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerShoppingCartId = table.Column<int>(type: "int", nullable: false),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastQuantityUpdateAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerShoppingCartItems", x => x.Id);
                    table.CheckConstraint("CK_CustomerShoppingCartItems_Quantity", "[Quantity] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_CustomerShoppingCartItems_CustomerShoppingCarts_CustomerShoppingCartId",
                        column: x => x.CustomerShoppingCartId,
                        principalTable: "CustomerShoppingCarts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerShoppingCartItems_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesChannelPrices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    UseCustomPrice = table.Column<bool>(type: "bit", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    LastUpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    LastPriceUpdateAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesChannelPrices", x => x.Id);
                    table.CheckConstraint("CK_SalesChannelPrices_Channel", "[Channel] IN (1, 2)");
                    table.CheckConstraint("CK_SalesChannelPrices_CustomPrice", "[UseCustomPrice] = 0 OR [Price] > 0");
                    table.CheckConstraint("CK_SalesChannelPrices_Discount", "[DiscountedPrice] IS NULL OR ([DiscountedPrice] > 0 AND [DiscountedPrice] <= [Price])");
                    table.CheckConstraint("CK_SalesChannelPrices_Price", "[Price] >= 0");
                    table.ForeignKey(
                        name: "FK_SalesChannelPrices_AspNetUsers_LastUpdatedByUserId",
                        column: x => x.LastUpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesChannelPrices_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VariantAttributeValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    ProductAttributeId = table.Column<int>(type: "int", nullable: false),
                    ProductAttributeValueId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VariantAttributeValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VariantAttributeValues_ProductAttributeValues_ProductAttributeId_ProductAttributeValueId",
                        columns: x => new { x.ProductAttributeId, x.ProductAttributeValueId },
                        principalTable: "ProductAttributeValues",
                        principalColumns: new[] { "ProductAttributeId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VariantAttributeValues_ProductAttributes_ProductAttributeId",
                        column: x => x.ProductAttributeId,
                        principalTable: "ProductAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VariantAttributeValues_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseInventories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    ReservedStock = table.Column<int>(type: "int", nullable: false),
                    MinimumStock = table.Column<int>(type: "int", nullable: false),
                    MaximumStock = table.Column<int>(type: "int", nullable: true),
                    ReorderPoint = table.Column<int>(type: "int", nullable: false),
                    ReorderQuantity = table.Column<int>(type: "int", nullable: false),
                    LowStockThreshold = table.Column<int>(type: "int", nullable: false),
                    AverageCostPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    LastPurchasePrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ZoneCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AisleCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RackCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ShelfCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BinCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StorageLocationDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastStockInAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastStockOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastStocktakingAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastAdjustmentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastCostUpdateAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AllowReservation = table.Column<bool>(type: "bit", nullable: false),
                    AllowOnlineSales = table.Column<bool>(type: "bit", nullable: false),
                    AllowInStoreSales = table.Column<bool>(type: "bit", nullable: false),
                    EnableStockAlerts = table.Column<bool>(type: "bit", nullable: false),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseInventories", x => x.Id);
                    table.UniqueConstraint("AK_WarehouseInventories_Id_ProductVariantId", x => new { x.Id, x.ProductVariantId });
                    table.CheckConstraint("CK_WarehouseInventories_AvailableStock", "[ReservedStock] <= [Stock]");
                    table.CheckConstraint("CK_WarehouseInventories_AverageCostPrice", "[AverageCostPrice] IS NULL OR [AverageCostPrice] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_LastPurchasePrice", "[LastPurchasePrice] IS NULL OR [LastPurchasePrice] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_LowStockThreshold", "[LowStockThreshold] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_MaximumStock", "[MaximumStock] IS NULL OR [MaximumStock] >= [MinimumStock]");
                    table.CheckConstraint("CK_WarehouseInventories_MinimumStock", "[MinimumStock] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_ReorderPoint", "[ReorderPoint] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_ReorderQuantity", "[ReorderQuantity] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_ReservedStock", "[ReservedStock] >= 0");
                    table.CheckConstraint("CK_WarehouseInventories_Stock", "[Stock] >= 0");
                    table.ForeignKey(
                        name: "FK_WarehouseInventories_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarehouseInventories_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderStatusHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: true),
                    ChangedByUserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsSystemGenerated = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatusHistories", x => x.Id);
                    table.CheckConstraint("CK_OrderStatusHistories_NewStatus", "[NewStatus] IN (1,2,3,4,5,6,7,8,9)");
                    table.CheckConstraint("CK_OrderStatusHistories_PreviousStatus", "[PreviousStatus] IS NULL OR [PreviousStatus] IN (1,2,3,4,5,6,7,8,9)");
                    table.CheckConstraint("CK_OrderStatusHistories_RecordStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                    table.ForeignKey(
                        name: "FK_OrderStatusHistories_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AutomaticDiscountStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: true),
                    PriceScope = table.Column<int>(type: "int", nullable: false),
                    AutomaticDiscountRuleId = table.Column<int>(type: "int", nullable: false),
                    IsApplied = table.Column<bool>(type: "bit", nullable: false),
                    IsManuallySuppressed = table.Column<bool>(type: "bit", nullable: false),
                    BasePriceAtEvaluation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ManualDiscountedPriceAtEvaluation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    UsedCustomPriceAtEvaluation = table.Column<bool>(type: "bit", nullable: true),
                    DecisionFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    AppliedRuleTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AppliedApprovalUserId = table.Column<int>(type: "int", nullable: true),
                    AppliedApprovalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CostPriceAtEvaluation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    TriggerValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AutomaticPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomaticDiscountStates", x => x.Id);
                    table.CheckConstraint("CK_AutoStates_Application", "([IsApplied] = 1 AND [IsManuallySuppressed] = 0 AND [AutomaticPrice] IS NOT NULL AND [AutomaticPrice] >= 0 AND [AutomaticPrice] < [BasePriceAtEvaluation] AND [AppliedAt] IS NOT NULL AND [ReleasedAt] IS NULL) OR ([IsApplied] = 0 AND [AutomaticPrice] IS NULL)");
                    table.CheckConstraint("CK_AutoStates_ApprovalSnapshot", "([AppliedApprovalUserId] IS NULL AND [AppliedApprovalAt] IS NULL) OR ([AppliedApprovalUserId] IS NOT NULL AND [AppliedApprovalAt] IS NOT NULL)");
                    table.CheckConstraint("CK_AutoStates_ManualDiscount", "[ManualDiscountedPriceAtEvaluation] IS NULL OR ([ManualDiscountedPriceAtEvaluation] >= 0 AND [ManualDiscountedPriceAtEvaluation] <= [BasePriceAtEvaluation])");
                    table.CheckConstraint("CK_AutoStates_RecordStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                    table.CheckConstraint("CK_AutoStates_Scope", "([PriceScope] = 1 AND [WarehouseInventoryId] IS NULL) OR ([PriceScope] = 2 AND [WarehouseInventoryId] IS NOT NULL)");
                    table.CheckConstraint("CK_AutoStates_Values", "[BasePriceAtEvaluation] >= 0 AND ([CostPriceAtEvaluation] IS NULL OR [CostPriceAtEvaluation] >= 0) AND [TriggerValue] >= 0");
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountStates_AutomaticDiscountRules_AutomaticDiscountRuleId",
                        column: x => x.AutomaticDiscountRuleId,
                        principalTable: "AutomaticDiscountRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountStates_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutomaticDiscountStates_WarehouseInventories_WarehouseInventoryId_ProductVariantId",
                        columns: x => new { x.WarehouseInventoryId, x.ProductVariantId },
                        principalTable: "WarehouseInventories",
                        principalColumns: new[] { "Id", "ProductVariantId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryReservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: false),
                    ReservationNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ReservationGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReferenceType = table.Column<int>(type: "int", nullable: false),
                    ReferenceId = table.Column<int>(type: "int", nullable: true),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReservedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CommittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastExtendedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReservedByUserId = table.Column<int>(type: "int", nullable: true),
                    ProductSKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProductTitle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CompletionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryReservations", x => x.Id);
                    table.CheckConstraint("CK_InventoryReservations_CompletionStatus", "(([Status] = 1 AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 2 AND [CommittedAt] IS NOT NULL AND [CommittedAt] >= [ReservedAt] AND [CommittedAt] < [ExpiresAt] AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 3 AND [ReleasedAt] IS NOT NULL AND [ReleasedAt] >= [ReservedAt] AND [CommittedAt] IS NULL AND [ExpiredAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 4 AND [ExpiredAt] IS NOT NULL AND [ExpiredAt] >= [ExpiresAt] AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [CancelledAt] IS NULL) OR ([Status] = 5 AND [CancelledAt] IS NOT NULL AND [CancelledAt] >= [ReservedAt] AND [CommittedAt] IS NULL AND [ReleasedAt] IS NULL AND [ExpiredAt] IS NULL))");
                    table.CheckConstraint("CK_InventoryReservations_Expiration", "[ExpiresAt] > [ReservedAt]");
                    table.CheckConstraint("CK_InventoryReservations_ExtendedAt", "[LastExtendedAt] IS NULL OR ([LastExtendedAt] >= [ReservedAt] AND [LastExtendedAt] < [ExpiresAt])");
                    table.CheckConstraint("CK_InventoryReservations_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_InventoryReservations_RecordStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                    table.CheckConstraint("CK_InventoryReservations_Status", "[Status] IN (1, 2, 3, 4, 5)");
                    table.ForeignKey(
                        name: "FK_InventoryReservations_AspNetUsers_ReservedByUserId",
                        column: x => x.ReservedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryReservations_WarehouseInventories_WarehouseInventoryId",
                        column: x => x.WarehouseInventoryId,
                        principalTable: "WarehouseInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: false),
                    TransactionNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OperationGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StockBefore = table.Column<int>(type: "int", nullable: false),
                    StockChange = table.Column<int>(type: "int", nullable: false),
                    StockAfter = table.Column<int>(type: "int", nullable: false),
                    ReservedStockBefore = table.Column<int>(type: "int", nullable: false),
                    ReservedStockChange = table.Column<int>(type: "int", nullable: false),
                    ReservedStockAfter = table.Column<int>(type: "int", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AverageCostBefore = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AverageCostAfter = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ReferenceType = table.Column<int>(type: "int", nullable: false),
                    ReferenceId = table.Column<int>(type: "int", nullable: true),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReversedTransactionId = table.Column<int>(type: "int", nullable: true),
                    PerformedByUserId = table.Column<int>(type: "int", nullable: true),
                    PerformedByUserName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ProductSKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProductTitle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    WarehouseCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WarehouseTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactions", x => x.Id);
                    table.CheckConstraint("CK_InventoryTransactions_AverageCostAfter", "[AverageCostAfter] IS NULL OR [AverageCostAfter] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_AverageCostBefore", "[AverageCostBefore] IS NULL OR [AverageCostBefore] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_ImmutableStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                    table.CheckConstraint("CK_InventoryTransactions_NonZeroChange", "[StockChange] <> 0 OR [ReservedStockChange] <> 0");
                    table.CheckConstraint("CK_InventoryTransactions_ReservationAfter", "[ReservedStockAfter] <= [StockAfter]");
                    table.CheckConstraint("CK_InventoryTransactions_ReservationBefore", "[ReservedStockBefore] <= [StockBefore]");
                    table.CheckConstraint("CK_InventoryTransactions_ReservedAfter", "[ReservedStockAfter] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_ReservedBalance", "[ReservedStockAfter] = CAST([ReservedStockBefore] AS BIGINT) + [ReservedStockChange]");
                    table.CheckConstraint("CK_InventoryTransactions_ReservedBefore", "[ReservedStockBefore] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_SelfReversal", "[ReversedTransactionId] IS NULL OR [ReversedTransactionId] <> [Id]");
                    table.CheckConstraint("CK_InventoryTransactions_StockAfter", "[StockAfter] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_StockBalance", "[StockAfter] = CAST([StockBefore] AS BIGINT) + [StockChange]");
                    table.CheckConstraint("CK_InventoryTransactions_StockBefore", "[StockBefore] >= 0");
                    table.CheckConstraint("CK_InventoryTransactions_UnitCost", "[UnitCost] IS NULL OR [UnitCost] >= 0");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_AspNetUsers_PerformedByUserId",
                        column: x => x.PerformedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_InventoryTransactions_ReversedTransactionId",
                        column: x => x.ReversedTransactionId,
                        principalTable: "InventoryTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_WarehouseInventories_WarehouseInventoryId",
                        column: x => x.WarehouseInventoryId,
                        principalTable: "WarehouseInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ProductVariantId = table.Column<int>(type: "int", nullable: true),
                    ProductTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ColorTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SizeTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitListPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UnitDiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineSubtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineDiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.CheckConstraint("CK_OrderItems_LineDiscountAmount", "[LineDiscountAmount] = [UnitDiscountAmount] * [Quantity]");
                    table.CheckConstraint("CK_OrderItems_LineSubtotal", "[LineSubtotal] = [UnitListPrice] * [Quantity]");
                    table.CheckConstraint("CK_OrderItems_LineTotal", "[LineTotal] = [Price] * [Quantity]");
                    table.CheckConstraint("CK_OrderItems_Price", "[Price] >= 0 AND [Price] = [UnitListPrice] - [UnitDiscountAmount]");
                    table.CheckConstraint("CK_OrderItems_ProductTitle", "LEN(LTRIM(RTRIM([ProductTitle]))) > 0");
                    table.CheckConstraint("CK_OrderItems_Quantity", "[Quantity] BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_OrderItems_UnitDiscountAmount", "[UnitDiscountAmount] >= 0 AND [UnitDiscountAmount] <= [UnitListPrice]");
                    table.CheckConstraint("CK_OrderItems_UnitListPrice", "[UnitListPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_WarehouseInventories_WarehouseInventoryId",
                        column: x => x.WarehouseInventoryId,
                        principalTable: "WarehouseInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductPriceHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OperationGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PriceScope = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: true),
                    ChangeType = table.Column<int>(type: "int", nullable: false),
                    OldPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OldDiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NewPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewDiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OldUseCustomPrice = table.Column<bool>(type: "bit", nullable: true),
                    NewUseCustomPrice = table.Column<bool>(type: "bit", nullable: true),
                    AppliedPercentage = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: true),
                    AppliedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AutomaticDiscountRuleId = table.Column<int>(type: "int", nullable: true),
                    AutomaticDiscountRuleTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OldAutomaticPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NewAutomaticPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OldResolvedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NewResolvedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AutomaticCostSnapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    AutomaticTriggerSnapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BelowCostApprovalUserId = table.Column<int>(type: "int", nullable: true),
                    BelowCostApprovalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AutomaticBelowCostAllowed = table.Column<bool>(type: "bit", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: true),
                    ChangedByUserName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ProductSKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProductTitle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    WarehouseCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    WarehouseTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPriceHistories", x => x.Id);
                    table.CheckConstraint("CK_PriceHistories_Channel", "([PriceScope] IN (1, 2) AND [Channel] IS NULL) OR ([PriceScope] = 3 AND [Channel] IS NOT NULL AND [Channel] IN (1, 2))");
                    table.CheckConstraint("CK_PriceHistories_ChannelEvent", "([PriceScope] = 3 AND [ChangeType] IN (16,17,18)) OR ([PriceScope] IN (1,2) AND [ChangeType] NOT IN (16,17,18))");
                    table.CheckConstraint("CK_PriceHistory_AutomaticApproval", "([AutomaticBelowCostAllowed] = 1 AND [BelowCostApprovalUserId] IS NOT NULL AND [BelowCostApprovalAt] IS NOT NULL) OR (([AutomaticBelowCostAllowed] IS NULL OR [AutomaticBelowCostAllowed] = 0) AND [BelowCostApprovalUserId] IS NULL AND [BelowCostApprovalAt] IS NULL)");
                    table.CheckConstraint("CK_PriceHistory_AutomaticEvent", "[ChangeType] NOT IN (13, 14, 15) OR ([AutomaticDiscountRuleId] IS NOT NULL AND [AutomaticDiscountRuleTitle] IS NOT NULL AND [OldResolvedPrice] IS NOT NULL AND [NewResolvedPrice] IS NOT NULL AND (([ChangeType] = 13 AND [OldAutomaticPrice] IS NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 14 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 15 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NULL)))");
                    table.CheckConstraint("CK_PriceHistory_AutomaticValues", "([OldAutomaticPrice] IS NULL OR [OldAutomaticPrice] >= 0) AND ([NewAutomaticPrice] IS NULL OR [NewAutomaticPrice] >= 0) AND ([OldResolvedPrice] IS NULL OR [OldResolvedPrice] >= 0) AND ([NewResolvedPrice] IS NULL OR [NewResolvedPrice] >= 0) AND ([AutomaticCostSnapshot] IS NULL OR [AutomaticCostSnapshot] >= 0) AND ([AutomaticTriggerSnapshot] IS NULL OR [AutomaticTriggerSnapshot] >= 0)");
                    table.CheckConstraint("CK_ProductPriceHistories_ChangeType", "[ChangeType] IN (1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,99)");
                    table.CheckConstraint("CK_ProductPriceHistories_CustomPriceAmount", "([OldUseCustomPrice] IS NULL OR [OldUseCustomPrice] = 0 OR ([OldPrice] IS NOT NULL AND [OldPrice] > 0)) AND ([NewUseCustomPrice] IS NULL OR [NewUseCustomPrice] = 0 OR [NewPrice] > 0)");
                    table.CheckConstraint("CK_ProductPriceHistories_CustomPriceScope", "([PriceScope] = 1 AND [OldUseCustomPrice] IS NULL AND [NewUseCustomPrice] IS NULL) OR ([PriceScope] IN (2, 3) AND [NewUseCustomPrice] IS NOT NULL)");
                    table.CheckConstraint("CK_ProductPriceHistories_IdempotencyKey", "LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0");
                    table.CheckConstraint("CK_ProductPriceHistories_NewDiscountedPrice", "[NewDiscountedPrice] IS NULL OR ([NewDiscountedPrice] >= 0 AND [NewDiscountedPrice] <= [NewPrice])");
                    table.CheckConstraint("CK_ProductPriceHistories_NewPrice", "[NewPrice] >= 0");
                    table.CheckConstraint("CK_ProductPriceHistories_OldDiscountedPrice", "[OldDiscountedPrice] IS NULL OR ([OldPrice] IS NOT NULL AND [OldDiscountedPrice] >= 0 AND [OldDiscountedPrice] <= [OldPrice])");
                    table.CheckConstraint("CK_ProductPriceHistories_OldPrice", "[OldPrice] IS NULL OR [OldPrice] >= 0");
                    table.CheckConstraint("CK_ProductPriceHistories_PriceScope", "([PriceScope] = 1 AND [WarehouseInventoryId] IS NULL) OR ([PriceScope] = 2 AND [WarehouseInventoryId] IS NOT NULL) OR ([PriceScope] = 3 AND [WarehouseInventoryId] IS NULL)");
                    table.CheckConstraint("CK_ProductPriceHistories_RecordStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                    table.ForeignKey(
                        name: "FK_ProductPriceHistories_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductPriceHistories_AutomaticDiscountRules_AutomaticDiscountRuleId",
                        column: x => x.AutomaticDiscountRuleId,
                        principalTable: "AutomaticDiscountRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductPriceHistories_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductPriceHistories_WarehouseInventories_WarehouseInventoryId_ProductVariantId",
                        columns: x => new { x.WarehouseInventoryId, x.ProductVariantId },
                        principalTable: "WarehouseInventories",
                        principalColumns: new[] { "Id", "ProductVariantId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseProductPrices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountedPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    UseCustomPrice = table.Column<bool>(type: "bit", nullable: false),
                    LastPriceUpdateAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseProductPrices", x => x.Id);
                    table.CheckConstraint("CK_WarehouseProductPrices_CustomPrice", "[UseCustomPrice] = 0 OR [Price] > 0");
                    table.CheckConstraint("CK_WarehouseProductPrices_DiscountedPrice", "[DiscountedPrice] IS NULL OR ([DiscountedPrice] >= 0 AND [DiscountedPrice] <= [Price])");
                    table.CheckConstraint("CK_WarehouseProductPrices_Price", "[Price] >= 0");
                    table.ForeignKey(
                        name: "FK_WarehouseProductPrices_AspNetUsers_LastUpdatedByUserId",
                        column: x => x.LastUpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarehouseProductPrices_WarehouseInventories_WarehouseInventoryId",
                        column: x => x.WarehouseInventoryId,
                        principalTable: "WarehouseInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_BelowCostApprovedByUserId",
                table: "AutomaticDiscountRules",
                column: "BelowCostApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_BrandId",
                table: "AutomaticDiscountRules",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_CategoryId",
                table: "AutomaticDiscountRules",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_Code",
                table: "AutomaticDiscountRules",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_IsDeleted_IsActive_Priority",
                table: "AutomaticDiscountRules",
                columns: new[] { "IsDeleted", "IsActive", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_LastChangedByUserId",
                table: "AutomaticDiscountRules",
                column: "LastChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_ProductAttributeId",
                table: "AutomaticDiscountRules",
                column: "ProductAttributeId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_ProductId",
                table: "AutomaticDiscountRules",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_ProductVariantId",
                table: "AutomaticDiscountRules",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountRules_WarehouseId",
                table: "AutomaticDiscountRules",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountStates_AutomaticDiscountRuleId_IsApplied",
                table: "AutomaticDiscountStates",
                columns: new[] { "AutomaticDiscountRuleId", "IsApplied" });

            migrationBuilder.CreateIndex(
                name: "IX_AutomaticDiscountStates_WarehouseInventoryId_ProductVariantId",
                table: "AutomaticDiscountStates",
                columns: new[] { "WarehouseInventoryId", "ProductVariantId" });

            migrationBuilder.CreateIndex(
                name: "UX_AutoStates_Global",
                table: "AutomaticDiscountStates",
                column: "ProductVariantId",
                unique: true,
                filter: "[PriceScope] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_AutoStates_Warehouse",
                table: "AutomaticDiscountStates",
                column: "WarehouseInventoryId",
                unique: true,
                filter: "[PriceScope] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_ParentCategoryId",
                table: "Categories",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAddresses_CustomerId_IsDeleted_IsActive",
                table: "CustomerAddresses",
                columns: new[] { "CustomerId", "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAddresses_Province_City",
                table: "CustomerAddresses",
                columns: new[] { "Province", "City" });

            migrationBuilder.CreateIndex(
                name: "UX_CustomerAddresses_Default",
                table: "CustomerAddresses",
                column: "CustomerId",
                unique: true,
                filter: "[IsDefault] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                table: "Customers",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_IsDeleted_IsActive",
                table: "Customers",
                columns: new[] { "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_LastName_FirstName",
                table: "Customers",
                columns: new[] { "LastName", "FirstName" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_MobileNumber",
                table: "Customers",
                column: "MobileNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_NationalCode",
                table: "Customers",
                column: "NationalCode");

            migrationBuilder.CreateIndex(
                name: "UX_Customers_CustomerCode",
                table: "Customers",
                column: "CustomerCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Customers_HolooCustomerCode",
                table: "Customers",
                column: "HolooCustomerCode",
                unique: true,
                filter: "[HolooCustomerCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Customers_UserId",
                table: "Customers",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerShoppingCartItems_CustomerShoppingCartId_IsDeleted_IsActive",
                table: "CustomerShoppingCartItems",
                columns: new[] { "CustomerShoppingCartId", "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerShoppingCartItems_ProductVariantId",
                table: "CustomerShoppingCartItems",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "UX_CustomerShoppingCartItems_Cart_Variant",
                table: "CustomerShoppingCartItems",
                columns: new[] { "CustomerShoppingCartId", "ProductVariantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerShoppingCarts_Status_LastActivityAt",
                table: "CustomerShoppingCarts",
                columns: new[] { "Status", "LastActivityAt" });

            migrationBuilder.CreateIndex(
                name: "UX_CustomerShoppingCarts_ActiveCustomer",
                table: "CustomerShoppingCarts",
                column: "CustomerId",
                unique: true,
                filter: "[CustomerId] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_CustomerShoppingCarts_ActiveGuest",
                table: "CustomerShoppingCarts",
                column: "GuestTokenHash",
                unique: true,
                filter: "[GuestTokenHash] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_Expiration",
                table: "InventoryReservations",
                column: "ExpiresAt",
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_Group",
                table: "InventoryReservations",
                column: "ReservationGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_InventoryStatus",
                table: "InventoryReservations",
                columns: new[] { "WarehouseInventoryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_Reference",
                table: "InventoryReservations",
                columns: new[] { "ReferenceType", "ReferenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_ReservedByUserId",
                table: "InventoryReservations",
                column: "ReservedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_InventoryReservations_IdempotencyKey",
                table: "InventoryReservations",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_InventoryReservations_Number",
                table: "InventoryReservations",
                column: "ReservationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_InventoryHistory",
                table: "InventoryTransactions",
                columns: new[] { "WarehouseInventoryId", "TransactionDate", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_OperationGroup",
                table: "InventoryTransactions",
                column: "OperationGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_PerformedByUserId",
                table: "InventoryTransactions",
                column: "PerformedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_Reference",
                table: "InventoryTransactions",
                columns: new[] { "ReferenceType", "ReferenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_ReversedTransactionId",
                table: "InventoryTransactions",
                column: "ReversedTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_Type_Date",
                table: "InventoryTransactions",
                columns: new[] { "TransactionType", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "UX_InventoryTransactions_IdempotencyKey",
                table: "InventoryTransactions",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_InventoryTransactions_Number",
                table: "InventoryTransactions",
                column: "TransactionNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_Order",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_Variant",
                table: "OrderItems",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_WarehouseInventory",
                table: "OrderItems",
                column: "WarehouseInventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Customer_Date",
                table: "Orders",
                columns: new[] { "CustomerId", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PaymentStatus_Date",
                table: "Orders",
                columns: new[] { "PaymentStatus", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ShoppingCart",
                table: "Orders",
                column: "CustomerShoppingCartId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_Date",
                table: "Orders",
                columns: new[] { "Status", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_User_Date",
                table: "Orders",
                columns: new[] { "UserId", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Warehouse_Status",
                table: "Orders",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_Orders_CheckoutOperationId",
                table: "Orders",
                column: "CheckoutOperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Orders_OrderNumber",
                table: "Orders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Orders_ReservationGroupId",
                table: "Orders",
                column: "ReservationGroupId",
                unique: true,
                filter: "[ReservationGroupId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistories_Order_Date",
                table: "OrderStatusHistories",
                columns: new[] { "OrderId", "ChangedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistories_System_Date",
                table: "OrderStatusHistories",
                columns: new[] { "IsSystemGenerated", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OtpCodes_MobileNumber_Code_IsUsed",
                table: "OtpCodes",
                columns: new[] { "MobileNumber", "Code", "IsUsed" });

            migrationBuilder.CreateIndex(
                name: "IX_OtpCodes_UserId",
                table: "OtpCodes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeAssignments_ProductAttributeId_ProductAttributeValueId",
                table: "ProductAttributeAssignments",
                columns: new[] { "ProductAttributeId", "ProductAttributeValueId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeAssignments_ProductAttributeValueId_IsDeleted_IsActive_ProductId",
                table: "ProductAttributeAssignments",
                columns: new[] { "ProductAttributeValueId", "IsDeleted", "IsActive", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeAssignments_ProductId_ProductAttributeId_IsDeleted_IsActive",
                table: "ProductAttributeAssignments",
                columns: new[] { "ProductId", "ProductAttributeId", "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeAssignments_ProductId_ProductAttributeId_ProductAttributeValueId",
                table: "ProductAttributeAssignments",
                columns: new[] { "ProductId", "ProductAttributeId", "ProductAttributeValueId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributes_Code",
                table: "ProductAttributes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributes_IsFilterable_IsActive_IsDeleted",
                table: "ProductAttributes",
                columns: new[] { "IsFilterable", "IsActive", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeValues_ProductAttributeId_Code",
                table: "ProductAttributeValues",
                columns: new[] { "ProductAttributeId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductAttributeValues_ProductAttributeId_IsActive_IsDeleted",
                table: "ProductAttributeValues",
                columns: new[] { "ProductAttributeId", "IsActive", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAuthor_AuthorId",
                table: "ProductAuthor",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductFeatures_ProductId",
                table: "ProductFeatures",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductImages_ProductId",
                table: "ProductImages",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistories_SalesChannel",
                table: "ProductPriceHistories",
                columns: new[] { "ProductVariantId", "Channel", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_AutomaticDiscountRuleId",
                table: "ProductPriceHistories",
                column: "AutomaticDiscountRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_ChangedByUserId",
                table: "ProductPriceHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_OperationGroup",
                table: "ProductPriceHistories",
                column: "OperationGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_Variant_Date",
                table: "ProductPriceHistories",
                columns: new[] { "ProductVariantId", "ChangedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_Warehouse_Date",
                table: "ProductPriceHistories",
                columns: new[] { "WarehouseInventoryId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPriceHistories_WarehouseInventoryId_ProductVariantId",
                table: "ProductPriceHistories",
                columns: new[] { "WarehouseInventoryId", "ProductVariantId" });

            migrationBuilder.CreateIndex(
                name: "UX_ProductPriceHistories_IdempotencyKey",
                table: "ProductPriceHistories",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_ProductId",
                table: "ProductReviews",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_UserId",
                table: "ProductReviews",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BrandId",
                table: "Products",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariants_ProductId_IsDeleted_IsActive",
                table: "ProductVariants",
                columns: new[] { "ProductId", "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariants_SKU",
                table: "ProductVariants",
                column: "SKU",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesChannelPrices_Channel_IsActive_IsDeleted_UseCustomPrice",
                table: "SalesChannelPrices",
                columns: new[] { "Channel", "IsActive", "IsDeleted", "UseCustomPrice" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesChannelPrices_LastUpdatedByUserId",
                table: "SalesChannelPrices",
                column: "LastUpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_SalesChannelPrices_Variant_Channel",
                table: "SalesChannelPrices",
                columns: new[] { "ProductVariantId", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecialOffers_ProductId",
                table: "SpecialOffers",
                column: "ProductId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VariantAttributeValues_ProductAttributeId_ProductAttributeValueId",
                table: "VariantAttributeValues",
                columns: new[] { "ProductAttributeId", "ProductAttributeValueId" });

            migrationBuilder.CreateIndex(
                name: "IX_VariantAttributeValues_ProductAttributeValueId_ProductVariantId",
                table: "VariantAttributeValues",
                columns: new[] { "ProductAttributeValueId", "ProductVariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_VariantAttributeValues_ProductVariantId_ProductAttributeId",
                table: "VariantAttributeValues",
                columns: new[] { "ProductVariantId", "ProductAttributeId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseInventories_OnlineSales",
                table: "WarehouseInventories",
                columns: new[] { "WarehouseId", "IsDeleted", "IsActive", "AllowOnlineSales" });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseInventories_ProductVariant",
                table: "WarehouseInventories",
                columns: new[] { "ProductVariantId", "IsDeleted", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseInventories_StorageLocation",
                table: "WarehouseInventories",
                columns: new[] { "WarehouseId", "ZoneCode", "RackCode" });

            migrationBuilder.CreateIndex(
                name: "UX_WarehouseInventories_Warehouse_Variant",
                table: "WarehouseInventories",
                columns: new[] { "WarehouseId", "ProductVariantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseProductPrices_LastUpdatedByUserId",
                table: "WarehouseProductPrices",
                column: "LastUpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_WarehouseProductPrices_Inventory",
                table: "WarehouseProductPrices",
                column: "WarehouseInventoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_Location",
                table: "Warehouses",
                columns: new[] { "Province", "City" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_OnlineFulfillment",
                table: "Warehouses",
                columns: new[] { "IsDeleted", "IsActive", "AllowOnlineSales", "OperationalStatus", "FulfillmentPriority" });

            migrationBuilder.CreateIndex(
                name: "UX_Warehouses_Code",
                table: "Warehouses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Warehouses_Default",
                table: "Warehouses",
                column: "IsDefault",
                unique: true,
                filter: "[IsDefault] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AutomaticDiscountStates");

            migrationBuilder.DropTable(
                name: "Banners");

            migrationBuilder.DropTable(
                name: "BlogPosts");

            migrationBuilder.DropTable(
                name: "CustomerAddresses");

            migrationBuilder.DropTable(
                name: "CustomerShoppingCartItems");

            migrationBuilder.DropTable(
                name: "DeveloperNotes");

            migrationBuilder.DropTable(
                name: "InventoryReservations");

            migrationBuilder.DropTable(
                name: "InventoryTransactions");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "OrderStatusHistories");

            migrationBuilder.DropTable(
                name: "OtpCodes");

            migrationBuilder.DropTable(
                name: "ProductAttributeAssignments");

            migrationBuilder.DropTable(
                name: "ProductAuthor");

            migrationBuilder.DropTable(
                name: "ProductFeatures");

            migrationBuilder.DropTable(
                name: "ProductImages");

            migrationBuilder.DropTable(
                name: "ProductPriceHistories");

            migrationBuilder.DropTable(
                name: "ProductReviews");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "SalesChannelPrices");

            migrationBuilder.DropTable(
                name: "SiteSettings");

            migrationBuilder.DropTable(
                name: "Sliders");

            migrationBuilder.DropTable(
                name: "SpecialOffers");

            migrationBuilder.DropTable(
                name: "VariantAttributeValues");

            migrationBuilder.DropTable(
                name: "WarehouseProductPrices");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Author");

            migrationBuilder.DropTable(
                name: "AutomaticDiscountRules");

            migrationBuilder.DropTable(
                name: "ProductAttributeValues");

            migrationBuilder.DropTable(
                name: "WarehouseInventories");

            migrationBuilder.DropTable(
                name: "CustomerShoppingCarts");

            migrationBuilder.DropTable(
                name: "ProductAttributes");

            migrationBuilder.DropTable(
                name: "ProductVariants");

            migrationBuilder.DropTable(
                name: "Warehouses");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Brands");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
