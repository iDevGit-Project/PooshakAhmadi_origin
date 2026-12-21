using Gbook.Domain.Context;
using Gbook.Web.Areas.Administrator.Models.Warehouse;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System.Security.Claims;

namespace PooshakAhmadi.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    [Authorize(Roles = "Developer,SuperAdmin,Admin")]
    public sealed class WarehouseController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ICentralInventoryService _inventoryService;
        private readonly ILogger<WarehouseController> _logger;


        // ==========================================
        // Constructor
        // ==========================================

        public WarehouseController(
            ApplicationDbContext db,ILogger<WarehouseController> logger, ICentralInventoryService inventoryService)
        {
            _db = db;
            _logger = logger;
            _inventoryService = inventoryService;
        }


        // ==========================================
        // GET: Warehouse/Index
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var warehouses = await _db.Warehouses
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.DisplayOrder)
                .ThenBy(x => x.Id)
                .ToListAsync(ct);

            return View(warehouses);
        }


        // ==========================================
        // GET: Warehouse/Create
        // ==========================================

        [HttpGet]
        public IActionResult Create()
        {
            var model = new WarehouseCreateViewModel
            {
                Country = "ایران",

                FulfillmentPriority = 100,

                DisplayOrder = 0,

                AllowOnlineSales = true,

                AllowInStoreSales = true,

                AllowStockIn = true,

                AllowStockOut = true,

                AllowReservation = true,

                AllowTransferOut = true,

                AllowTransferIn = true,

                AllowReturns = true,

                AllowStockAdjustment = true
            };

            return View(model);
        }


        // ==========================================
        // POST: Warehouse/Create
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WarehouseCreateViewModel model, CancellationToken ct)
        {
            if (model == null)
            {
                return BadRequest();
            }

            // ==========================================
            // Initial Model Binding & Validation Check
            // ==========================================

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // ======================================
            // Normalize Input
            // ======================================

            model.Code = model.Code?.Trim()
                ?? string.Empty;

            model.Title = model.Title?.Trim()
                ?? string.Empty;

            model.Country = model.Country?.Trim()
                ?? string.Empty;

            model.Description =
                NormalizeOptional(model.Description);

            model.ManagerName =
                NormalizeOptional(model.ManagerName);

            model.PhoneNumber =
                NormalizeOptional(model.PhoneNumber);

            model.MobileNumber =
                NormalizeOptional(model.MobileNumber);

            model.Email =
                NormalizeOptional(model.Email);

            model.Province =
                NormalizeOptional(model.Province);

            model.City =
                NormalizeOptional(model.City);

            model.Address =
                NormalizeOptional(model.Address);

            model.PostalCode =
                NormalizeOptional(model.PostalCode);

            model.InternalNotes =
                NormalizeOptional(model.InternalNotes);

            // ==========================================
            // Revalidate Normalized Warehouse Model
            // ==========================================

            ModelState.ClearValidationState(string.Empty);

            if (!TryValidateModel(model) || !ModelState.IsValid)
            {
                return View(model);
            }


            // ======================================
            // Duplicate Warehouse Code
            // ======================================

            bool codeExists = await _db.Warehouses
                .IgnoreQueryFilters()
                .AnyAsync(
                    x => x.Code == model.Code,
                    ct);

            if (codeExists)
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "این کد انبار قبلاً در سیستم ثبت شده است.");

                return View(model);
            }


            // ======================================
            // Create Warehouse Entity
            // ======================================

            var warehouse = new Warehouse
            {
                Code = model.Code,

                Title = model.Title,

                Description = model.Description,

                ManagerName = model.ManagerName,

                PhoneNumber = model.PhoneNumber,

                MobileNumber = model.MobileNumber,

                Email = model.Email,

                Country = model.Country,

                Province = model.Province,

                City = model.City,

                Address = model.Address,

                PostalCode = model.PostalCode,


                // ==================================
                // Warehouse Configuration
                // ==================================

                WarehouseType = WarehouseType.Central,

                CapacityUnit = WarehouseCapacityUnit.Piece,

                OperationalStatus =
                    WarehouseOperationalStatus.Operational,


                // ==================================
                // Default Warehouse
                // ==================================

                IsDefault = false,


                // ==================================
                // Sales Configuration
                // ==================================

                AllowOnlineSales = model.AllowOnlineSales,

                AllowInStoreSales = model.AllowInStoreSales,


                // ==================================
                // Inventory Permissions
                // ==================================

                AllowStockIn = model.AllowStockIn,

                AllowStockOut = model.AllowStockOut,

                AllowReservation = model.AllowReservation,

                AllowTransferOut = model.AllowTransferOut,

                AllowTransferIn = model.AllowTransferIn,

                AllowReturns = model.AllowReturns,

                AllowStockAdjustment =
                    model.AllowStockAdjustment,


                // ==================================
                // Fulfillment Configuration
                // ==================================

                FulfillmentPriority =
                    model.FulfillmentPriority,

                DisplayOrder = model.DisplayOrder,


                // ==================================
                // Additional Information
                // ==================================

                InternalNotes = model.InternalNotes,

                OpeningDate = DateTime.UtcNow,

                ClosingDate = null,


                // ==================================
                // Entity Lifecycle
                // ==================================

                IsActive = true,

                IsDeleted = false
            };


            // ======================================
            // Save Warehouse
            // ======================================

            try
            {
                _db.Warehouses.Add(warehouse);

                await _db.SaveChangesAsync(ct);

                TempData["SuccessMessage"] =
                    "انبار جدید با موفقیت ثبت شد.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while creating warehouse. Code: {WarehouseCode}",
                    model.Code);

                _db.Entry(warehouse).State =
                    EntityState.Detached;

                bool duplicateCode = await _db.Warehouses
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.Code == model.Code,
                        ct);

                if (duplicateCode)
                {
                    ModelState.AddModelError(
                        nameof(model.Code),
                        "این کد انبار قبلاً ثبت شده است.");
                }
                else
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "ثبت اطلاعات انبار با خطای پایگاه داده مواجه شد.");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while creating warehouse. Code: {WarehouseCode}",
                    model.Code);

                _db.Entry(warehouse).State =
                    EntityState.Detached;

                ModelState.AddModelError(
                    string.Empty,
                    "خطایی در ثبت انبار رخ داد.");

                return View(model);
            }
        }


        // ==========================================
        // Normalize Optional Text
        // ==========================================

#nullable enable annotations
        private static string? NormalizeOptional(
            string? value)
#nullable restore annotations
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        // ==========================================
        // POST: Set Default Warehouse
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(
            int warehouseId,
            string expectedRowVersion,
            CancellationToken ct)
        {
            if (warehouseId <= 0 ||
                string.IsNullOrWhiteSpace(expectedRowVersion))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات انبار انتخاب‌شده معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Resolve Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate RowVersion
            // ======================================

            byte[] rowVersion;

            try
            {
                rowVersion = Convert.FromBase64String(
                    expectedRowVersion);

                if (rowVersion.Length != 8)
                {
                    throw new FormatException(
                        "Invalid warehouse RowVersion.");
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه اطلاعات انبار معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Set Default Via Central Service
            // ======================================

            try
            {
                var request = new SetDefaultWarehouseRequest
                {
                    WarehouseId = warehouseId,

                    ExpectedRowVersion = rowVersion
                };

                await _inventoryService.SetDefaultWarehouseAsync(
                    request,
                    actorUserId,
                    ct);

                TempData["SuccessMessage"] =
                    "انبار موردنظر با موفقیت به‌عنوان انبار پیش‌فرض تعیین شد.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات انبار تغییر کرده است. صفحه را مجدداً بارگذاری کنید.";
            }
            catch (UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] =
                    "مجوز تعیین انبار پیش‌فرض برای حساب کاربری شما وجود ندارد.";
            }
            catch (KeyNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Default warehouse operation rejected. WarehouseId: {WarehouseId}",
                    warehouseId);

                TempData["ErrorMessage"] = ex.Message;
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to set default warehouse. WarehouseId: {WarehouseId}",
                    warehouseId);

                TempData["ErrorMessage"] =
                    "خطایی در تعیین انبار پیش‌فرض رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
