using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Infrastructure.Repositories;
using Gbook.Infrastructure.Security;
using Gbook.Infrastructure.Services;
using Gbook.Web.Areas.Administrator.Constants;
using Gbook.Web.Helpers;
using Gbook.Web.Mappings;
using Gbook.Web.Middlewares;
using Gbook.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Orders.Interfaces;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Infrastructure.Inventory;
using PooshakAhmadi.Infrastructure.Orders;
using PooshakAhmadi.Infrastructure.Pricing;
using PooshakAhmadi.Infrastructure.ShoppingCart;
using PooshakAhmadi.Web.Services;
using System.Globalization;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ==============================
// افزودن Rate Limiting (برای جلوگیری از SMS Bombing) - [اضافه شده]
// ==============================
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("OtpPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            // لیمیت بر اساس IP کاربر
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? context.TraceIdentifier,
            factory: partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 1, // 1 درخواست مجاز
                Window = TimeSpan.FromMinutes(1), // در هر 1 دقیقه
                QueueLimit = 0
            }));
});

// ==============================
// DbContext & Identity
// ==============================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("conPooshakAhmadiSQL")));

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = false;

    // [اصلاح بسیار مهم]: باید حروف هم مجاز باشند تا اکانت‌های Admin/Developer ساخته شوند
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddRoles<ApplicationRole>()
.AddClaimsPrincipalFactory<CustomClaimsPrincipalFactory>();

// ==============================
// ادامه تنظیمات قبلی شما (بدون تغییر) ...
// ==============================

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]);

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<ISmsService, KavenegarSmsService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<DeveloperAccountProtectionService>();
builder.Services.AddHttpClient<ISmsService, KavenegarSmsService>();

// ==========================================
// ASP.NET Core Identity Authentication Cookie
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Administrator/Account/Login";

    options.AccessDeniedPath =
        "/Administrator/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromDays(7);

    options.SlidingExpiration = true;

    options.Cookie.Name = "PooshakAhmadi.Auth";

    options.Cookie.HttpOnly = true;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;

    options.Cookie.SameSite =
        SameSiteMode.Lax;
});


// ==========================================
// JWT Authentication
// ==========================================

builder.Services
    .AddAuthentication()
    .AddJwtBearer(
        JwtBearerDefaults.AuthenticationScheme,
        options =>
        {
            options.RequireHttpsMetadata = true;

            options.SaveToken = false;

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,

                    IssuerSigningKey =
                        new SymmetricSecurityKey(secretKey),

                    ValidateIssuer = true,

                    ValidIssuer = jwtSettings["Issuer"],

                    ValidateAudience = true,

                    ValidAudience = jwtSettings["Audience"],

                    ValidateLifetime = true,

                    ClockSkew = TimeSpan.Zero
                };
        });

//.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
//{
//    options.RequireHttpsMetadata = false;
//    options.SaveToken = true;
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuerSigningKey = true,
//        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
//        ValidateIssuer = true,
//        ValidIssuer = jwtSettings["Issuer"],
//        ValidateAudience = true,
//        ValidAudience = jwtSettings["Audience"],
//        ValidateLifetime = true,
//        ClockSkew = TimeSpan.Zero
//    };
//});

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization();

builder.Services.AddTransient<PersianDateTimeConvert>();

builder.Services.AddLocalization();
var supportedCultures = new[] { new CultureInfo("fa-IR") };

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("fa-IR");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});


builder.Services.AddControllersWithViews();

builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);


// ==========================================
// Smart Pricing Architecture v3.0
// ==========================================

builder.Services.AddSingleton(
    new SmartPricingOptions
    {
        ManagerRoles = new[]
        {
            "Admin",
            "SuperAdmin",
            "Developer"
        },

        EnableBackgroundReconciliation = false,

        ReconciliationInterval =
            TimeSpan.FromMinutes(5),

        PageSize = 100
    });


// ==========================================
// Inventory-Based Pricing Engine
// ==========================================

builder.Services.AddScoped<
    InventoryBasedPricingEngine>();

builder.Services.AddScoped<
    IInventoryBasedPricingEngine>(sp =>
        sp.GetRequiredService<
            InventoryBasedPricingEngine>());

builder.Services.AddHostedService<
    SmartPricingReconciliationWorker>();


// ==========================================
// Sales Channel Pricing System
// ==========================================

builder.Services.AddSingleton(
    new SalesChannelPricingOptions
    {
        AllowIndependentOnlinePrices = false
    });

builder.Services.AddScoped<ISalesChannelPricingService, SalesChannelPricingService>();


// ==========================================
// Central Inventory Service V1.0
// ==========================================

builder.Services.AddScoped<
    CentralInventoryService>();

builder.Services.AddScoped<
    ICentralInventoryService>(sp =>
        sp.GetRequiredService<
            CentralInventoryService>());


// ==========================================
// Inventory Reservation Options
// ==========================================

builder.Services.AddSingleton(
    new InventoryReservationOptions
    {
        ReservationDuration =
            TimeSpan.FromMinutes(15),

        EnableBackgroundExpiration = false,

        ExpirationCheckInterval =
            TimeSpan.FromMinutes(1),

        ExpirationBatchSize = 100
    });


// ==========================================
// Inventory Reservation Worker
// ==========================================

builder.Services.AddHostedService<
    InventoryReservationExpirationWorker>();

// ==========================================
// Inventory-Based Pricing Engine
// ==========================================

builder.Services.AddScoped<InventoryBasedPricingEngine>();

builder.Services.AddScoped<IInventoryBasedPricingEngine>(
    sp => sp.GetRequiredService<InventoryBasedPricingEngine>()
);


// ==========================================
// Smart Pricing Background Worker
// ==========================================

builder.Services.AddHostedService<SmartPricingReconciliationWorker>();

// ==========================================
// Central Inventory Service V1.0
// ==========================================

builder.Services.AddScoped<CentralInventoryService>();

builder.Services.AddScoped<ICentralInventoryService>(
    sp => sp.GetRequiredService<CentralInventoryService>());


// ==========================================
// Inventory Reservation Options
// ==========================================

builder.Services.AddSingleton(
    new InventoryReservationOptions
    {
        ReservationDuration =
            TimeSpan.FromMinutes(15),

        EnableBackgroundExpiration = false,

        ExpirationCheckInterval =
            TimeSpan.FromMinutes(1),

        ExpirationBatchSize = 100
    });


// ==========================================
// Inventory Reservation Background Worker
// ==========================================

builder.Services.AddHostedService<
    InventoryReservationExpirationWorker>();


// ==========================================
// Shopping Cart Services
// ==========================================

builder.Services.AddScoped<IShoppingCartService, ShoppingCartService>();

// ==========================================
// Checkout Preview Service
// ==========================================

builder.Services.AddScoped<ICartCheckoutPreviewService, CartCheckoutPreviewService>();

// ==========================================
// Order Management Service
// ==========================================

builder.Services.AddScoped<IOrderService, OrderService>();

// ==========================================
// Build Application
// ==========================================

var app = builder.Build();

app.UseMiddleware<ErrorHandlerMiddleware>();

// ==========================================
// Database Verification & Initial Seeding
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var logger =
        services.GetRequiredService<ILogger<Program>>();

    try
    {
        var context =
            services.GetRequiredService<ApplicationDbContext>();

        var databaseName =
            context.Database.GetDbConnection().Database;

        const string expectedDatabase =
            "DB_ShopPooshakAhmadi";

        if (!string.Equals(
                databaseName,
                expectedDatabase,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Incorrect database connection: {databaseName}");
        }

        if (!await context.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Cannot connect to the main shop database.");
        }

        var pendingMigrations =
            (await context.Database.GetPendingMigrationsAsync())
            .ToList();

        if (pendingMigrations.Count > 0)
        {
            throw new InvalidOperationException(
                "Pending migrations detected: " +
                string.Join(", ", pendingMigrations));
        }

        logger.LogInformation(
            "Database verification succeeded: {Database}",
            databaseName);

        // ------------------------------------------
        // Create initial roles and administrative users
        // ------------------------------------------

        // Initial seeding completed successfully.
        // Disabled during normal application startup.
        //
        // DO NOT enable this automatically again.
        // Use a controlled administrative bootstrap
        // procedure if initialization is required.

        // await DbInitializer.SeedRolesAndUsersAsync(services);

        logger.LogInformation(
            "Database verification completed. Initial seeding is disabled.");
    }
    catch (Exception ex)
    {
        logger.LogCritical(
            ex,
            "Database verification or initialization failed.");

        throw;
    }
}

//using (var scope = app.Services.CreateScope())
//{
//    var services = scope.ServiceProvider;
//    try
//    {
//        var context = services.GetRequiredService<ApplicationDbContext>();
//        context.Database.Migrate();
//        await DbInitializer.SeedRolesAndUsersAsync(services);
//    }
//    catch (Exception ex)
//    {
//        var logger = services.GetRequiredService<ILogger<Program>>();
//        logger.LogError(ex, "An error occurred while seeding the database.");
//    }
//}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

//app.UseStatusCodePagesWithReExecute("/Error/HttpError", "?statusCode={0}");
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
        context.Response.Headers.Append("Pragma", "no-cache");
        context.Response.Headers.Append("Expires", "0");
        return Task.CompletedTask;
    });
    await next();
});

// ==============================
// فعال‌سازی میان‌افزارهای امنیتی
// ==============================
app.UseRouting();

// [اضافه شده]: باید دقیقاً بعد از UseRouting و قبل از احراز هویت قرار بگیرد
app.UseRateLimiter();

app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

//var builder = WebApplication.CreateBuilder(args);

//// ==============================
//// افزودن Rate Limiting (برای جلوگیری از SMS Bombing) - [اضافه شده]
//// ==============================
//builder.Services.AddRateLimiter(options =>
//{
//    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
//    options.AddPolicy("OtpPolicy", context =>
//        RateLimitPartition.GetFixedWindowLimiter(
//            // لیمیت بر اساس IP کاربر
//            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? context.TraceIdentifier,
//            factory: partition => new FixedWindowRateLimiterOptions
//            {
//                AutoReplenishment = true,
//                PermitLimit = 1, // 1 درخواست مجاز
//                Window = TimeSpan.FromMinutes(1), // در هر 1 دقیقه
//                QueueLimit = 0
//            }));
//});

//// ==============================
//// DbContext & Identity
//// ==============================
//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("conPooshakAhmadiSQL")));

//builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
//{
//    options.Password.RequiredLength = 12;
//    options.Password.RequireDigit = true;
//    options.Password.RequireNonAlphanumeric = true;
//    options.Password.RequireUppercase = true;
//    options.Password.RequireLowercase = true;

//    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
//    options.Lockout.MaxFailedAccessAttempts = 5;
//    options.Lockout.AllowedForNewUsers = true;

//    options.User.RequireUniqueEmail = false;

//    // [اصلاح بسیار مهم]: باید حروف هم مجاز باشند تا اکانت‌های Admin/Developer ساخته شوند
//    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

//    options.SignIn.RequireConfirmedEmail = false;
//    options.SignIn.RequireConfirmedPhoneNumber = false;
//})
//.AddEntityFrameworkStores<ApplicationDbContext>()
//.AddDefaultTokenProviders()
//.AddRoles<ApplicationRole>()
//.AddClaimsPrincipalFactory<CustomClaimsPrincipalFactory>();

//// ==============================
//// ادامه تنظیمات قبلی شما (بدون تغییر) ...
//// ==============================

//var jwtSettings = builder.Configuration.GetSection("JwtSettings");
//var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]);

//builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
//builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
//builder.Services.AddScoped<IAuthService, AuthService>();
//builder.Services.AddScoped<IProfileService, ProfileService>();
//builder.Services.AddScoped<ISmsService, KavenegarSmsService>();
//builder.Services.AddScoped<IFileService, FileService>();
//builder.Services.AddHttpClient<ISmsService, KavenegarSmsService>();

//// ==========================================
//// ASP.NET Core Identity Authentication Cookie
//// ==========================================

//builder.Services.ConfigureApplicationCookie(options =>
//{
//    options.LoginPath = "/Administrator/Account/Login";

//    options.AccessDeniedPath =
//        "/Administrator/Account/AccessDenied";

//    options.ExpireTimeSpan = TimeSpan.FromDays(7);

//    options.SlidingExpiration = true;

//    options.Cookie.Name = "PooshakAhmadi.Auth";

//    options.Cookie.HttpOnly = true;

//    options.Cookie.SecurePolicy =
//        CookieSecurePolicy.Always;

//    options.Cookie.SameSite =
//        SameSiteMode.Lax;
//});


//// ==========================================
//// JWT Authentication
//// ==========================================

//builder.Services
//    .AddAuthentication()
//    .AddJwtBearer(
//        JwtBearerDefaults.AuthenticationScheme,
//        options =>
//        {
//            options.RequireHttpsMetadata = true;

//            options.SaveToken = false;

//            options.TokenValidationParameters =
//                new TokenValidationParameters
//                {
//                    ValidateIssuerSigningKey = true,

//                    IssuerSigningKey =
//                        new SymmetricSecurityKey(secretKey),

//                    ValidateIssuer = true,

//                    ValidIssuer = jwtSettings["Issuer"],

//                    ValidateAudience = true,

//                    ValidAudience = jwtSettings["Audience"],

//                    ValidateLifetime = true,

//                    ClockSkew = TimeSpan.Zero
//                };
//        });

////.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
////{
////    options.RequireHttpsMetadata = false;
////    options.SaveToken = true;
////    options.TokenValidationParameters = new TokenValidationParameters
////    {
////        ValidateIssuerSigningKey = true,
////        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
////        ValidateIssuer = true,
////        ValidIssuer = jwtSettings["Issuer"],
////        ValidateAudience = true,
////        ValidAudience = jwtSettings["Audience"],
////        ValidateLifetime = true,
////        ClockSkew = TimeSpan.Zero
////    };
////});

//builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
//builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
//builder.Services.AddAuthorization();

//builder.Services.AddTransient<PersianDateTimeConvert>();

//builder.Services.AddLocalization();
//var supportedCultures = new[] { new CultureInfo("fa-IR") };

//builder.Services.Configure<RequestLocalizationOptions>(options =>
//{
//    options.DefaultRequestCulture = new RequestCulture("fa-IR");
//    options.SupportedCultures = supportedCultures;
//    options.SupportedUICultures = supportedCultures;
//});

//builder.Services.AddAntiforgery(options =>
//{
//    options.HeaderName = "RequestVerificationToken";
//});


//builder.Services.AddControllersWithViews();

//builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);


//// ==========================================
//// Smart Pricing Architecture v3.0
//// ==========================================

//builder.Services.AddSingleton(
//    new SmartPricingOptions
//    {
//        ManagerRoles = new[]
//        {
//            "Admin",
//            "SuperAdmin"
//        },

//        EnableBackgroundReconciliation = false,

//        ReconciliationInterval =
//            TimeSpan.FromMinutes(5),

//        PageSize = 100
//    });


//// ==========================================
//// Inventory-Based Pricing Engine
//// ==========================================

//builder.Services.AddScoped<
//    InventoryBasedPricingEngine>();

//builder.Services.AddScoped<
//    IInventoryBasedPricingEngine>(sp =>
//        sp.GetRequiredService<
//            InventoryBasedPricingEngine>());

//builder.Services.AddHostedService<
//    SmartPricingReconciliationWorker>();


//// ==========================================
//// Sales Channel Pricing System
//// ==========================================

//builder.Services.AddSingleton(
//    new SalesChannelPricingOptions
//    {
//        AllowIndependentOnlinePrices = false
//    });

//builder.Services.AddScoped<ISalesChannelPricingService, SalesChannelPricingService>();


//// ==========================================
//// Central Inventory Service V1.0
//// ==========================================

//builder.Services.AddScoped<
//    CentralInventoryService>();

//builder.Services.AddScoped<
//    ICentralInventoryService>(sp =>
//        sp.GetRequiredService<
//            CentralInventoryService>());


//// ==========================================
//// Inventory Reservation Options
//// ==========================================

//builder.Services.AddSingleton(
//    new InventoryReservationOptions
//    {
//        ReservationDuration =
//            TimeSpan.FromMinutes(15),

//        EnableBackgroundExpiration = false,

//        ExpirationCheckInterval =
//            TimeSpan.FromMinutes(1),

//        ExpirationBatchSize = 100
//    });


//// ==========================================
//// Inventory Reservation Worker
//// ==========================================

//builder.Services.AddHostedService<
//    InventoryReservationExpirationWorker>();

//// ==========================================
//// Inventory-Based Pricing Engine
//// ==========================================

//builder.Services.AddScoped<InventoryBasedPricingEngine>();

//builder.Services.AddScoped<IInventoryBasedPricingEngine>(
//    sp => sp.GetRequiredService<InventoryBasedPricingEngine>()
//);


//// ==========================================
//// Smart Pricing Background Worker
//// ==========================================

//builder.Services.AddHostedService<SmartPricingReconciliationWorker>();

//// ==========================================
//// Central Inventory Service V1.0
//// ==========================================

//builder.Services.AddScoped<CentralInventoryService>();

//builder.Services.AddScoped<ICentralInventoryService>(
//    sp => sp.GetRequiredService<CentralInventoryService>());


//// ==========================================
//// Inventory Reservation Options
//// ==========================================

//builder.Services.AddSingleton(
//    new InventoryReservationOptions
//    {
//        ReservationDuration =
//            TimeSpan.FromMinutes(15),

//        EnableBackgroundExpiration = false,

//        ExpirationCheckInterval =
//            TimeSpan.FromMinutes(1),

//        ExpirationBatchSize = 100
//    });


//// ==========================================
//// Inventory Reservation Background Worker
//// ==========================================

//builder.Services.AddHostedService<
//    InventoryReservationExpirationWorker>();


//// ==========================================
//// Shopping Cart Services
//// ==========================================

//builder.Services.AddScoped<IShoppingCartService, ShoppingCartService>();

//// ==========================================
//// Checkout Preview Service
//// ==========================================

//builder.Services.AddScoped<ICartCheckoutPreviewService, CartCheckoutPreviewService>();

//// ==========================================
//// Order Management Service
//// ==========================================

//builder.Services.AddScoped<IOrderService, OrderService>();

//// ==========================================
//// Build Application
//// ==========================================

//var app = builder.Build();

//app.UseMiddleware<ErrorHandlerMiddleware>();

//// ==========================================
//// Database Verification & Initial Seeding
//// ==========================================

//using (var scope = app.Services.CreateScope())
//{
//    var services = scope.ServiceProvider;

//    var logger =
//        services.GetRequiredService<ILogger<Program>>();

//    try
//    {
//        var context =
//            services.GetRequiredService<ApplicationDbContext>();

//        var databaseName =
//            context.Database.GetDbConnection().Database;

//        const string expectedDatabase =
//            "DB_ShopPooshakAhmadi";

//        if (!string.Equals(
//                databaseName,
//                expectedDatabase,
//                StringComparison.OrdinalIgnoreCase))
//        {
//            throw new InvalidOperationException(
//                $"Incorrect database connection: {databaseName}");
//        }

//        if (!await context.Database.CanConnectAsync())
//        {
//            throw new InvalidOperationException(
//                "Cannot connect to the main shop database.");
//        }

//        var pendingMigrations =
//            (await context.Database.GetPendingMigrationsAsync())
//            .ToList();

//        if (pendingMigrations.Count > 0)
//        {
//            throw new InvalidOperationException(
//                "Pending migrations detected: " +
//                string.Join(", ", pendingMigrations));
//        }

//        logger.LogInformation(
//            "Database verification succeeded: {Database}",
//            databaseName);

//        // ------------------------------------------
//        // Create initial roles and administrative users
//        // ------------------------------------------

//        await DbInitializer.SeedRolesAndUsersAsync(services);

//        logger.LogInformation(
//            "Initial roles and users seeding completed.");
//    }
//    catch (Exception ex)
//    {
//        logger.LogCritical(
//            ex,
//            "Database verification or initialization failed.");

//        throw;
//    }
//}

////using (var scope = app.Services.CreateScope())
////{
////    var services = scope.ServiceProvider;
////    try
////    {
////        var context = services.GetRequiredService<ApplicationDbContext>();
////        context.Database.Migrate();
////        await DbInitializer.SeedRolesAndUsersAsync(services);
////    }
////    catch (Exception ex)
////    {
////        var logger = services.GetRequiredService<ILogger<Program>>();
////        logger.LogError(ex, "An error occurred while seeding the database.");
////    }
////}

//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();

app.UseStatusCodePagesWithReExecute("/Error/HttpError", "?statusCode={0}");
//app.Use(async (context, next) =>
//{
//    context.Response.OnStarting(() =>
//    {
//        context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
//        context.Response.Headers.Append("Pragma", "no-cache");
//        context.Response.Headers.Append("Expires", "0");
//        return Task.CompletedTask;
//    });
//    await next();
//});

//// ==============================
//// فعال‌سازی میان‌افزارهای امنیتی
//// ==============================
//app.UseRouting();

//// [اضافه شده]: باید دقیقاً بعد از UseRouting و قبل از احراز هویت قرار بگیرد
//app.UseRateLimiter();

//app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

//app.UseAuthentication();
//app.UseAuthorization();

//app.MapControllerRoute(
//    name: "areas",
//    pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");

//app.Run();