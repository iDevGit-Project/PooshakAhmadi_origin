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
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Infrastructure.Inventory;
using PooshakAhmadi.Infrastructure.Orders;
using PooshakAhmadi.Infrastructure.Payments;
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
    options.AddPolicy("AdminReauthenticationPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5),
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

    options.Events.OnValidatePrincipal = async context =>
    {
        // Preserve the framework's normal security-stamp validation.
        await Microsoft.AspNetCore.Identity.SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true) return;

        var area = context.HttpContext.Request.RouteValues["area"]?.ToString();
        var administrative = string.Equals(area, "Administrator", StringComparison.OrdinalIgnoreCase)
            || context.HttpContext.Request.Path.StartsWithSegments("/Administrator", StringComparison.OrdinalIgnoreCase);
        if (!administrative) return;

        var manager = context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await manager.ValidateSecurityStampAsync(context.Principal);
        var roles = user != null && user.IsActive ? await users.GetRolesAsync(user) : null;
        if (user == null || !user.IsActive || roles == null || !roles.Any(r =>
            r == "Developer" || r == "SuperAdmin" || r == "Admin"))
        {
            context.RejectPrincipal();
            await manager.SignOutAsync();
            return;
        }

        // Current roles/permissions replace stale cookie claims for this request.
        // Do not renew the cookie on every request; retain normal sliding expiry.
        context.ReplacePrincipal(await manager.CreateUserPrincipalAsync(user));
    };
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

            options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                    var user = context.Principal == null ? null : await users.GetUserAsync(context.Principal);
                    if (user == null || !user.IsActive)
                    {
                        context.Fail("Invalid account.");
                        return;
                    }
                    var stamp = await users.GetSecurityStampAsync(user);
                    var expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(stamp)));
                    if (!string.Equals(context.Principal!.FindFirst("session_version")?.Value, expected, StringComparison.Ordinal))
                    {
                        context.Fail("Session expired.");
                        return;
                    }
                    var currentRoles = await users.GetRolesAsync(user);
                    var identity = context.Principal.Identity as System.Security.Claims.ClaimsIdentity;
                    if (identity == null) { context.Fail("Invalid identity."); return; }
                    var tokenRoles = identity.FindAll(identity.RoleClaimType).Select(c => c.Value)
                        .ToHashSet(StringComparer.Ordinal);
                    var effectiveRoles = new HashSet<string>(StringComparer.Ordinal);
                    var roles = context.HttpContext.RequestServices.GetRequiredService<RoleManager<ApplicationRole>>();
                    var allowed = Gbook.Infrastructure.DbTools.Permissions.GenerateAllPermissions(currentRoles.Contains("Developer"))
                        .Select(p => p.PolicyName).ToHashSet(StringComparer.Ordinal);
                    var currentPermissions = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                    foreach (var roleName in currentRoles)
                    {
                        var role = await roles.FindByNameAsync(roleName);
                        if (role == null) continue;
                        var grants = await roles.GetClaimsAsync(role);
                        if (ApplicationRole.IsSuspended(roleName, grants)) continue;
                        effectiveRoles.Add(roleName);
                        foreach (var claim in grants)
                            if (claim.Type == "Permission" && allowed.Contains(claim.Value)) currentPermissions.Add(claim.Value);
                    }
                    if (!tokenRoles.SetEquals(effectiveRoles))
                    {
                        context.Fail("Role membership changed.");
                        return;
                    }
                    foreach (var claim in identity.FindAll("Permission").ToList())
                        if (!currentPermissions.Contains(claim.Value)) identity.RemoveClaim(claim);
                }
            };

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

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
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


builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<Gbook.Web.Areas.Administrator.Controllers.PanelPermissionFilter>();
    options.Filters.Add<Gbook.Web.Areas.Administrator.Controllers.PanelHistoryFilter>();
});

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


// ==========================================
// Smart Pricing Reconciliation Worker
// ==========================================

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

builder.Services.AddScoped<
    ISalesChannelPricingService,
    SalesChannelPricingService>();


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
// Inventory Reservation Expiration Worker
// ==========================================

builder.Services.AddHostedService<
    InventoryReservationExpirationWorker>();

// ==========================================
// Shopping Cart Services
// ==========================================

builder.Services.AddScoped<IShoppingCartService, ShoppingCartService>();
builder.Services.AddScoped<Gbook.Web.Services.ShopCartAccess>();

// ==========================================
// Checkout Preview Service
// ==========================================

builder.Services.AddScoped<ICartCheckoutPreviewService, CartCheckoutPreviewService>();

// ==========================================
// Order Management Service
// ==========================================

builder.Services.AddScoped<IOrderService, OrderService>();

builder.Services.Configure<ZarinPalOptions>(builder.Configuration.GetSection("Payments:ZarinPal"));
builder.Services.AddScoped<ZarinPalSettings>();
builder.Services.AddHttpClient<ZarinPalGateway>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.MaxResponseContentBufferSize = 64 * 1024;
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false
});
builder.Services.AddKeyedTransient<IPaymentGateway>(ZarinPalGateway.GatewayName,
    (services, _) => services.GetRequiredService<ZarinPalGateway>());
builder.Services.AddScoped<ICheckoutPaymentService>(services => new CheckoutPaymentService(
    services.GetRequiredService<ApplicationDbContext>(),
    services.GetRequiredKeyedService<IPaymentGateway>(ZarinPalGateway.GatewayName),
    services.GetRequiredService<CentralInventoryService>()));

// ==========================================
// Build Application
// ==========================================

var app = builder.Build();

app.UseMiddleware<ErrorHandlerMiddleware>();

// ==========================================
// تنظیمات پایگاه داده و اتصال به نقش های تعریف شده شده در سیستم
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var logger =
        services.GetRequiredService<ILogger<Program>>();

    try
    {
        // ==========================================
        // 1. Resolve ApplicationDbContext
        // ==========================================

        var context =
            services.GetRequiredService<ApplicationDbContext>();

        var connection =
            context.Database.GetDbConnection();

        var databaseName = connection.Database;
        var serverName = connection.DataSource;

        // ==========================================
        // 2. Validate Database Name
        // ==========================================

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

        // ==========================================
        // 3. Verify Database Connectivity
        // ==========================================

        if (!await context.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Cannot connect to the main shop database.");
        }

        // ==========================================
        // 4. Verify Pending Migrations
        // ==========================================

        var pendingMigrations =
            (await context.Database.GetPendingMigrationsAsync())
            .ToList();

        if (pendingMigrations.Count > 0)
        {
            throw new InvalidOperationException(
                "Pending migrations detected: " +
                string.Join(", ", pendingMigrations));
        }

        // ==========================================
        // 5. Log Verified Database Destination
        // ==========================================

        logger.LogInformation(
            "Database verification succeeded. Server: {Server}; Database: {Database}",
            serverName,
            databaseName);

        // ==========================================
        // 6. Read Controlled Seeding Configuration
        // ==========================================

        var enableInitialSeeding =
            builder.Configuration.GetValue<bool>(
                "DatabaseInitialization:EnableInitialSeeding");

        // ==========================================
        // 7. Execute Initial Seeding If Enabled
        // ==========================================

        if (enableInitialSeeding)
        {
            // Initial roles and administrative users
            // must only be created through DbInitializer.
            //
            // This option must be enabled explicitly
            // on the intended development computer.

            logger.LogInformation(
                "Initial database seeding is enabled.");

            await DbInitializer.SeedRolesAndUsersAsync(
                services);

            logger.LogInformation(
                "Initial roles and users seeding completed.");
        }
        else
        {
            // Normal application startup.
            // No initial roles or users are recreated.

            logger.LogInformation(
                "Database verification completed. Initial seeding is disabled.");
        }
    }
    catch (Exception ex)
    {
        // ==========================================
        // 8. Critical Error Handling
        // ==========================================

        logger.LogCritical(
            ex,
            "Database verification or initialization failed.");

        throw;
    }
}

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

app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

app.UseAuthentication();
// Account-based rate limits require authenticated identity.
app.UseRateLimiter();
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
//builder.Services.AddScoped<DeveloperAccountProtectionService>();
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
//            "SuperAdmin",
//            "Developer"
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


//// ==========================================
//// Smart Pricing Reconciliation Worker
//// ==========================================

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

//builder.Services.AddScoped<
//    ISalesChannelPricingService,
//    SalesChannelPricingService>();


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
//// Inventory Reservation Expiration Worker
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
//// تنظیمات پایگاه داده و اتصال به نقش های تعریف شده شده در سیستم
//// ==========================================

//using (var scope = app.Services.CreateScope())
//{
//    var services = scope.ServiceProvider;

//    var logger =
//        services.GetRequiredService<ILogger<Program>>();

//    try
//    {
//        // ==========================================
//        // 1. Resolve ApplicationDbContext
//        // ==========================================

//        var context =
//            services.GetRequiredService<ApplicationDbContext>();

//        var connection =
//            context.Database.GetDbConnection();

//        var databaseName = connection.Database;
//        var serverName = connection.DataSource;

//        // ==========================================
//        // 2. Validate Database Name
//        // ==========================================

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

//        // ==========================================
//        // 3. Verify Database Connectivity
//        // ==========================================

//        if (!await context.Database.CanConnectAsync())
//        {
//            throw new InvalidOperationException(
//                "Cannot connect to the main shop database.");
//        }

//        // ==========================================
//        // 4. Verify Pending Migrations
//        // ==========================================

//        var pendingMigrations =
//            (await context.Database.GetPendingMigrationsAsync())
//            .ToList();

//        if (pendingMigrations.Count > 0)
//        {
//            throw new InvalidOperationException(
//                "Pending migrations detected: " +
//                string.Join(", ", pendingMigrations));
//        }

//        // ==========================================
//        // 5. Log Verified Database Destination
//        // ==========================================

//        logger.LogInformation(
//            "Database verification succeeded. Server: {Server}; Database: {Database}",
//            serverName,
//            databaseName);

//        // ==========================================
//        // 6. Read Controlled Seeding Configuration
//        // ==========================================

//        var enableInitialSeeding =
//            builder.Configuration.GetValue<bool>(
//                "DatabaseInitialization:EnableInitialSeeding");

//        // ==========================================
//        // 7. Execute Initial Seeding If Enabled
//        // ==========================================

//        if (enableInitialSeeding)
//        {
//            // Initial roles and administrative users
//            // must only be created through DbInitializer.
//            //
//            // This option must be enabled explicitly
//            // on the intended development computer.

//            logger.LogInformation(
//                "Initial database seeding is enabled.");

//            await DbInitializer.SeedRolesAndUsersAsync(
//                services);

//            logger.LogInformation(
//                "Initial roles and users seeding completed.");
//        }
//        else
//        {
//            // Normal application startup.
//            // No initial roles or users are recreated.

//            logger.LogInformation(
//                "Database verification completed. Initial seeding is disabled.");
//        }
//    }
//    catch (Exception ex)
//    {
//        // ==========================================
//        // 8. Critical Error Handling
//        // ==========================================

//        logger.LogCritical(
//            ex,
//            "Database verification or initialization failed.");

//        throw;
//    }
//}

//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();

////app.UseStatusCodePagesWithReExecute("/Error/HttpError", "?statusCode={0}");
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