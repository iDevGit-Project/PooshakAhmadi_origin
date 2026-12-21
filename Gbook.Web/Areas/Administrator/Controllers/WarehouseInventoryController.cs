using Gbook.Domain.Context;
using Gbook.Web.Areas.Administrator.Models.Warehouse;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Enums;
using System.Security.Claims;

namespace PooshakAhmadi.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    [Authorize(Roles = "Developer,SuperAdmin,Admin")]
    public sealed class WarehouseInventoryController : Controller
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly ApplicationDbContext _db;

        private readonly ICentralInventoryService _inventoryService;

        private readonly ILogger<WarehouseInventoryController> _logger;


        // ==========================================
        // Constructor
        // ==========================================

        public WarehouseInventoryController(
            ApplicationDbContext db,
            ICentralInventoryService inventoryService,
            ILogger<WarehouseInventoryController> logger)
        {
            _db = db;

            _inventoryService = inventoryService;

            _logger = logger;
        }


        // ==========================================
        // GET: WarehouseInventory/Index
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken ct)
        {
            var model = new WarehouseInventoryInitializeViewModel();

            await LoadPageDataAsync(ct);

            return View(model);
        }


        // ==========================================
        // POST: WarehouseInventory/Initialize
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Initialize(WarehouseInventoryInitializeViewModel model, CancellationToken ct)
        {
            // ======================================
            // Validate Input
            // ======================================

            if (!ModelState.IsValid)
            {
                await LoadPageDataAsync(ct);

                return View("Index", model);
            }


            // ======================================
            // Resolve Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdValue,
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Normalize Optional Information
            // ======================================

#nullable enable annotations
            string? internalNotes =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.InternalNotes)
                    ? null
                    : model.InternalNotes.Trim();


            // ======================================
            // Map ViewModel To Application DTO
            // ======================================

            var request = new InitializeInventoryRequest
            {
                // Warehouse & SKU
                WarehouseId = model.WarehouseId,

                ProductVariantId = model.ProductVariantId,


                // Inventory Thresholds
                MinimumStock = model.MinimumStock,

                MaximumStock = model.MaximumStock,

                LowStockThreshold = model.LowStockThreshold,

                ReorderPoint = model.ReorderPoint,

                ReorderQuantity = model.ReorderQuantity,


                // Sales Permissions
                AllowOnlineSales = model.AllowOnlineSales,

                AllowInStoreSales = model.AllowInStoreSales,

                AllowReservation = model.AllowReservation,

                EnableStockAlerts = model.EnableStockAlerts,


                // Additional Information
                InternalNotes = internalNotes
            };


            // ======================================
            // Initialize Inventory Via Central Service
            // ======================================

            try
            {
                var result =
                    await _inventoryService.InitializeInventoryAsync(
                        request,
                        actorUserId,
                        ct);


                // ==================================
                // Verify Service Result
                // ==================================

                if (result.WarehouseInventoryId <= 0 ||
                    result.WarehouseId != model.WarehouseId ||
                    result.ProductVariantId !=
                        model.ProductVariantId)
                {
                    throw new InvalidOperationException(
                        "نتیجه اتصال کالا به انبار معتبر نیست.");
                }


                // ==================================
                // Success Message
                // ==================================

                TempData["SuccessMessage"] =
                    "اتصال SKU به انبار با موفقیت بررسی و ثبت شد. " +
                    "موجودی افتتاحیه هنوز ثبت نشده است.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Business Validation Errors
            // ======================================

            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized warehouse inventory initialization. " +
                    "WarehouseId: {WarehouseId}, VariantId: {VariantId}",
                    model.WarehouseId,
                    model.ProductVariantId);

                TempData["ErrorMessage"] =
                    "مجوز انجام عملیات مدیریت موجودی وجود ندارد.";
            }
            catch (KeyNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Warehouse inventory initialization rejected. " +
                    "WarehouseId: {WarehouseId}, VariantId: {VariantId}",
                    model.WarehouseId,
                    model.ProductVariantId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Database Errors
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error during warehouse inventory initialization. " +
                    "WarehouseId: {WarehouseId}, VariantId: {VariantId}",
                    model.WarehouseId,
                    model.ProductVariantId);

                TempData["ErrorMessage"] =
                    "ثبت اتصال کالا به انبار با خطای پایگاه داده مواجه شد.";
            }


            // ======================================
            // Unexpected Errors
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected warehouse inventory initialization error. " +
                    "WarehouseId: {WarehouseId}, VariantId: {VariantId}",
                    model.WarehouseId,
                    model.ProductVariantId);

                TempData["ErrorMessage"] =
                    "خطایی در اتصال کالا به انبار رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // POST: Warehouse Inventory Opening Stock
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OpeningStock(WarehouseOpeningStockViewModel model, CancellationToken ct)
        {
            // ======================================
            // Validate Input Model
            // ======================================

            if (model == null)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات درخواست موجودی افتتاحیه معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ==========================================
            // Validate Opening Stock Description
            // ==========================================

            if (string.IsNullOrWhiteSpace(model.Description))
            {
                TempData["ErrorMessage"] =
                    "ثبت توضیحات مربوط به موجودی افتتاحیه الزامی است.";

                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات موجودی افتتاحیه معتبر نیست. " +
                    "مقادیر واردشده را بررسی کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Resolve Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdValue,
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Validate OperationId
            // ======================================

            if (model.OperationId == Guid.Empty)
            {
                TempData["ErrorMessage"] =
                    "شناسه عملیات موجودی افتتاحیه معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Decode Expected RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion = Convert.FromBase64String(
                    model.ExpectedRowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    TempData["ErrorMessage"] =
                        "نسخه اطلاعات موجودی معتبر نیست. " +
                        "صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه اطلاعات موجودی نامعتبر است. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Normalize Optional Information
            // ======================================

#nullable enable annotations
            string? referenceNumber =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.ReferenceNumber)
                    ? null
                    : model.ReferenceNumber.Trim();

#nullable enable annotations
            string? description =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim();

#nullable enable annotations
            string? internalNotes =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.InternalNotes)
                    ? null
                    : model.InternalNotes.Trim();


            // ======================================
            // Prepare Stock Operation Request
            // ======================================

            var request = new StockOperationRequest
            {
                // ==================================
                // Inventory Identification
                // ==================================

                WarehouseInventoryId =
                    model.WarehouseInventoryId,


                // ==================================
                // Operation Identification
                // ==================================

                OperationId = model.OperationId,

                TransactionType =
                    InventoryTransactionType.OpeningStock,


                // ==================================
                // Quantity & Cost
                // ==================================

                Quantity = model.Quantity,

                UnitCost = model.UnitCost,


                // ==================================
                // Reference Information
                // ==================================

                ReferenceType =
                    InventoryReferenceType.Manual,

                ReferenceId = null,

                ReferenceNumber = referenceNumber,


                // ==================================
                // Optimistic Concurrency
                // ==================================

                ExpectedRowVersion = expectedRowVersion,


                // ==================================
                // Additional Information
                // ==================================

                Description = description,

                InternalNotes = internalNotes
            };


            // ======================================
            // Execute Via Central Inventory Service
            // ======================================

            try
            {
                var result =
                    await _inventoryService.IncreaseStockAsync(
                        request,
                        actorUserId,
                        ct);


                // ==================================
                // Validate Service Result
                // ==================================

                if (result.WarehouseInventoryId !=
                        model.WarehouseInventoryId ||
                    result.OperationId != model.OperationId ||
                    result.TransactionType !=
                        InventoryTransactionType.OpeningStock)
                {
                    _logger.LogError(
                        "Unexpected opening stock result. " +
                        "InventoryId: {InventoryId}, " +
                        "OperationId: {OperationId}",
                        model.WarehouseInventoryId,
                        model.OperationId);

                    TempData["ErrorMessage"] =
                        "نتیجه عملیات افتتاحیه نیازمند بررسی است. " +
                        "پیش از تلاش مجدد، گردش موجودی انبار را بررسی کنید.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Idempotency Result
                // ==================================

                if (result.IsDuplicateOperation)
                {
                    TempData["InfoMessage"] =
                        "این عملیات افتتاحیه قبلاً ثبت شده است. " +
                        "موجودی مجدداً افزایش پیدا نکرد.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Success Message
                // ==================================

                TempData["SuccessMessage"] =
                    "موجودی افتتاحیه با موفقیت ثبت شد. " +
                    "گردش انبار نیز در سیستم ذخیره شد.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Optimistic Concurrency Errors
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Opening stock concurrency conflict. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "موجودی انبار توسط عملیات دیگری تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";
            }


            // ======================================
            // Authorization Errors
            // ======================================

            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized opening stock operation. " +
                    "InventoryId: {InventoryId}, " +
                    "ActorId: {ActorId}",
                    model.WarehouseInventoryId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "مجوز ثبت موجودی افتتاحیه برای حساب کاربری شما وجود ندارد.";
            }


            // ======================================
            // Inventory Not Found
            // ======================================

            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Opening stock inventory not found. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "رکورد موجودی انتخاب‌شده یافت نشد.";
            }


            // ======================================
            // Request Validation Errors
            // ======================================

            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Invalid opening stock request. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Business Rule Violations
            // ======================================

            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Opening stock operation rejected. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Database Errors
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Opening stock database error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "وضعیت ثبت موجودی افتتاحیه مشخص نیست. " +
                    "پیش از ارسال مجدد، گردش موجودی را بررسی کنید.";
            }


            // ======================================
            // Unexpected Errors
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected opening stock error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "خطایی در ثبت موجودی افتتاحیه رخ داد. " +
                    "پیش از تلاش مجدد، وضعیت موجودی و گردش انبار را بررسی کنید.";
            }

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // POST: Warehouse Inventory Stock In
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StockIn(WarehouseStockInViewModel model, CancellationToken ct)
        {
            // ======================================
            // Model Validation
            // ======================================

            if (model == null || !ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ورود کالا معتبر نیست. مقادیر فرم را بررسی کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdValue,
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Operation Identification
            // ======================================

            if (model.OperationId == Guid.Empty)
            {
                TempData["ErrorMessage"] =
                    "شناسه عملیات ورود کالا معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Validate RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion = Convert.FromBase64String(
                    model.ExpectedRowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    TempData["ErrorMessage"] =
                        "نسخه موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Normalize Optional Values
            // ======================================

#nullable enable annotations
            string? referenceNumber =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.ReferenceNumber)
                    ? null
                    : model.ReferenceNumber.Trim();

#nullable enable annotations
            string? description =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim();

#nullable enable annotations
            string? internalNotes =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.InternalNotes)
                    ? null
                    : model.InternalNotes.Trim();


            // ======================================
            // Prepare Central Inventory Request
            // ======================================

            var request = new StockOperationRequest
            {
                WarehouseInventoryId =
                    model.WarehouseInventoryId,

                OperationId = model.OperationId,

                TransactionType =
                    InventoryTransactionType.StockIn,

                Quantity = model.Quantity,

                UnitCost = model.UnitCost,

                ReferenceType =
                    InventoryReferenceType.Manual,

                ReferenceId = null,

                ReferenceNumber = referenceNumber,

                ExpectedRowVersion = expectedRowVersion,

                Description = description,

                InternalNotes = internalNotes
            };


            // ======================================
            // Execute Central Stock In
            // ======================================

            try
            {
                var result =
                    await _inventoryService.IncreaseStockAsync(
                        request,
                        actorUserId,
                        ct);


                // ==================================
                // Verify Result
                // ==================================

                if (result.WarehouseInventoryId !=
                        model.WarehouseInventoryId ||
                    result.OperationId != model.OperationId ||
                    result.TransactionType !=
                        InventoryTransactionType.StockIn)
                {
                    _logger.LogError(
                        "Unexpected StockIn result. " +
                        "InventoryId: {InventoryId}, OperationId: {OperationId}",
                        model.WarehouseInventoryId,
                        model.OperationId);

                    TempData["ErrorMessage"] =
                        "وضعیت ثبت ورود کالا نیازمند بررسی است. " +
                        "پیش از تلاش مجدد، گردش موجودی را بررسی کنید.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Duplicate Operation
                // ==================================

                if (result.IsDuplicateOperation)
                {
                    TempData["InfoMessage"] =
                        "این عملیات قبلاً ثبت شده است و موجودی مجدداً افزایش نیافت.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Success
                // ==================================

                TempData["SuccessMessage"] =
                    "ورود کالا با موفقیت ثبت شد و گردش موجودی به‌روزرسانی شد.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "StockIn concurrency conflict. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "موجودی انبار تغییر کرده است. صفحه را مجدداً بارگذاری کنید.";
            }


            // ======================================
            // Authorization
            // ======================================

            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized StockIn. InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "مجوز ورود کالا به انبار برای این حساب کاربری وجود ندارد.";
            }


            // ======================================
            // Invalid Request
            // ======================================

            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Business Rule Violation
            // ======================================

            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "StockIn rejected. InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Inventory Not Found
            // ======================================

            catch (KeyNotFoundException)
            {
                TempData["ErrorMessage"] =
                    "رکورد موجودی انتخاب‌شده یافت نشد.";
            }


            // ======================================
            // Database Errors
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "StockIn database error. InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "وضعیت ثبت ورود کالا مشخص نیست. " +
                    "پیش از ارسال مجدد، گردش انبار را بررسی کنید.";
            }


            // ======================================
            // Unexpected Errors
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected StockIn error. InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "خطایی هنگام ورود کالا رخ داد. " +
                    "پیش از ثبت مجدد، وضعیت موجودی را بررسی کنید.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // POST: Warehouse Inventory Stock Out
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StockOut(
            WarehouseStockOutViewModel model,
            CancellationToken ct)
        {
            // ======================================
            // Validate Input Model
            // ======================================

            if (model == null || !ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات خروج کالا معتبر نیست. مقادیر فرم را بررسی کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Resolve Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdValue,
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Validate OperationId
            // ======================================

            if (model.OperationId == Guid.Empty)
            {
                TempData["ErrorMessage"] =
                    "شناسه عملیات خروج کالا معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Validate Expected RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion = Convert.FromBase64String(
                    model.ExpectedRowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    TempData["ErrorMessage"] =
                        "نسخه اطلاعات موجودی معتبر نیست. " +
                        "صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه اطلاعات موجودی معتبر نیست. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Normalize Optional Information
            // ======================================

#nullable enable annotations
            string? referenceNumber =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.ReferenceNumber)
                    ? null
                    : model.ReferenceNumber.Trim();

#nullable enable annotations
            string? description =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim();

#nullable enable annotations
            string? internalNotes =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.InternalNotes)
                    ? null
                    : model.InternalNotes.Trim();


            // ======================================
            // Prepare Central Inventory Request
            // ======================================

            var request = new StockOperationRequest
            {
                // Inventory Identification
                WarehouseInventoryId =
                    model.WarehouseInventoryId,

                // Operation Identification
                OperationId =
                    model.OperationId,

                TransactionType =
                    InventoryTransactionType.StockOut,

                // Quantity & Cost
                Quantity =
                    model.Quantity,

                UnitCost = null,

                // Reference Information
                ReferenceType =
                    InventoryReferenceType.Manual,

                ReferenceId = null,

                ReferenceNumber =
                    referenceNumber,

                // Optimistic Concurrency
                ExpectedRowVersion =
                    expectedRowVersion,

                // Additional Information
                Description =
                    description,

                InternalNotes =
                    internalNotes
            };


            // ======================================
            // Execute Via Central Inventory Service
            // ======================================

            try
            {
                var result =
                    await _inventoryService.DecreaseStockAsync(
                        request,
                        actorUserId,
                        ct);


                // ==================================
                // Verify Service Result
                // ==================================

                if (result.WarehouseInventoryId !=
                        model.WarehouseInventoryId ||
                    result.OperationId !=
                        model.OperationId ||
                    result.TransactionType !=
                        InventoryTransactionType.StockOut)
                {
                    _logger.LogError(
                        "Unexpected StockOut result. " +
                        "InventoryId: {InventoryId}, " +
                        "OperationId: {OperationId}",
                        model.WarehouseInventoryId,
                        model.OperationId);

                    TempData["ErrorMessage"] =
                        "وضعیت ثبت خروج کالا نیازمند بررسی است. " +
                        "پیش از تلاش مجدد، گردش موجودی را بررسی کنید.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Duplicate Operation
                // ==================================

                if (result.IsDuplicateOperation)
                {
                    TempData["InfoMessage"] =
                        "این عملیات خروج قبلاً ثبت شده است " +
                        "و موجودی مجدداً کاهش پیدا نکرد.";

                    return RedirectToAction(nameof(Index));
                }


                // ==================================
                // Successful Stock Out
                // ==================================

                TempData["SuccessMessage"] =
                    "خروج مدیریتی کالا با موفقیت ثبت شد " +
                    "و گردش موجودی انبار به‌روزرسانی شد.";

                return RedirectToAction(nameof(Index));
            }


            // ======================================
            // Optimistic Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "StockOut concurrency conflict. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "موجودی انبار توسط عملیات دیگری تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";
            }


            // ======================================
            // Authorization Error
            // ======================================

            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized StockOut. " +
                    "InventoryId: {InventoryId}, " +
                    "ActorId: {ActorId}",
                    model.WarehouseInventoryId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "مجوز خروج مدیریتی کالا برای حساب کاربری شما وجود ندارد.";
            }


            // ======================================
            // Inventory Not Found
            // ======================================

            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "StockOut inventory not found. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "رکورد موجودی انتخاب‌شده یافت نشد.";
            }


            // ======================================
            // Invalid Request
            // ======================================

            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Invalid StockOut request. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Business Rule Violation
            // ======================================

            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "StockOut rejected. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] = ex.Message;
            }


            // ======================================
            // Database Error
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "StockOut database error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "وضعیت ثبت خروج کالا مشخص نیست. " +
                    "پیش از ارسال مجدد، گردش انبار را بررسی کنید.";
            }


            // ======================================
            // Unexpected Error
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected StockOut error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "خطایی هنگام خروج کالا رخ داد. " +
                    "پیش از تلاش مجدد، وضعیت موجودی و گردش انبار را بررسی کنید.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // POST: Adjust Stock / Stocktaking
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(
            WarehouseStockAdjustmentViewModel model,
            CancellationToken ct)
        {
            // ======================================
            // Validate Input Model
            // ======================================

            if (model == null || !ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات اصلاح موجودی معتبر نیست. مقادیر فرم را بررسی کنید.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate Description
            // ======================================

            if (string.IsNullOrWhiteSpace(model.Description))
            {
                TempData["ErrorMessage"] =
                    "ثبت علت اصلاح موجودی یا انبارگردانی الزامی است.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Resolve Current User
            // ======================================

#nullable enable annotations
            string? userIdValue = User.FindFirstValue(
#nullable restore annotations
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    userIdValue,
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه کاربر جاری معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate OperationId
            // ======================================

            if (model.OperationId == Guid.Empty)
            {
                TempData["ErrorMessage"] =
                    "شناسه عملیات اصلاح موجودی معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate Expected RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion = Convert.FromBase64String(
                    model.ExpectedRowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    TempData["ErrorMessage"] =
                        "نسخه رکورد موجودی معتبر نیست. " +
                        "صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد موجودی معتبر نیست. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Determine Transaction Type
            // ======================================

            InventoryTransactionType transactionType =
                model.IsStocktaking
                    ? InventoryTransactionType.StocktakingAdjustment
                    : InventoryTransactionType.PositiveAdjustment;

            // ======================================
            // Normalize Optional Information
            // ======================================

#nullable enable annotations
            string? referenceNumber =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.ReferenceNumber)
                    ? null
                    : model.ReferenceNumber.Trim();

            string description =
                model.Description.Trim();

#nullable enable annotations
            string? internalNotes =
#nullable restore annotations
                string.IsNullOrWhiteSpace(model.InternalNotes)
                    ? null
                    : model.InternalNotes.Trim();

            // ======================================
            // Prepare Central Inventory Request
            // ======================================

            var request = new StockOperationRequest
            {
                WarehouseInventoryId =
                    model.WarehouseInventoryId,

                OperationId =
                    model.OperationId,

                TransactionType =
                    transactionType,

                // Quantity is FINAL stock, not stock change.
                Quantity =
                    model.Quantity,

                UnitCost = null,

                ReferenceType =
                    InventoryReferenceType.Manual,

                ReferenceId = null,

                ReferenceNumber =
                    referenceNumber,

                ExpectedRowVersion =
                    expectedRowVersion,

                Description =
                    description,

                InternalNotes =
                    internalNotes
            };

            // ======================================
            // Execute Via Central Inventory Service
            // ======================================

            try
            {
                var result =
                    await _inventoryService.AdjustStockAsync(
                        request,
                        actorUserId,
                        ct);

                // ==================================
                // Verify Service Result
                // ==================================

                bool validTransactionType =
                    model.IsStocktaking
                        ? result.TransactionType ==
                            InventoryTransactionType.StocktakingAdjustment
                        : result.TransactionType ==
                            InventoryTransactionType.PositiveAdjustment ||
                          result.TransactionType ==
                            InventoryTransactionType.NegativeAdjustment;

                if (result.WarehouseInventoryId !=
                        model.WarehouseInventoryId ||
                    result.OperationId != model.OperationId ||
                    !validTransactionType)
                {
                    _logger.LogError(
                        "Unexpected AdjustStock result. " +
                        "InventoryId: {InventoryId}, " +
                        "OperationId: {OperationId}",
                        model.WarehouseInventoryId,
                        model.OperationId);

                    TempData["ErrorMessage"] =
                        "وضعیت ثبت اصلاح موجودی نیازمند بررسی است. " +
                        "پیش از تلاش مجدد، گردش موجودی را بررسی کنید.";

                    return RedirectToAction(nameof(Index));
                }

                // ==================================
                // Duplicate Operation
                // ==================================

                if (result.IsDuplicateOperation)
                {
                    TempData["InfoMessage"] =
                        "این عملیات قبلاً ثبت شده است " +
                        "و موجودی مجدداً تغییر نکرد.";

                    return RedirectToAction(nameof(Index));
                }

                // ==================================
                // Success
                // ==================================

                TempData["SuccessMessage"] =
                    model.IsStocktaking
                        ? "انبارگردانی با موفقیت ثبت شد و موجودی به‌روزرسانی شد."
                        : "اصلاح موجودی با موفقیت ثبت شد و گردش انبار به‌روزرسانی شد.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "AdjustStock concurrency conflict. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "موجودی انبار توسط عملیات دیگری تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";
            }

            // ======================================
            // Authorization Error
            // ======================================

            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized AdjustStock. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "مجوز اصلاح موجودی برای حساب کاربری شما وجود ندارد.";
            }

            // ======================================
            // Inventory Not Found
            // ======================================

            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "AdjustStock inventory not found. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] =
                    "رکورد موجودی انتخاب‌شده یافت نشد.";
            }

            // ======================================
            // Invalid Request
            // ======================================

            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Invalid AdjustStock request. " +
                    "InventoryId: {InventoryId}",
                    model.WarehouseInventoryId);

                TempData["ErrorMessage"] = ex.Message;
            }

            // ======================================
            // Business Rule Violation
            // ======================================

            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "AdjustStock rejected. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] = ex.Message;
            }

            // ======================================
            // Database Error
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "AdjustStock database error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "وضعیت ثبت اصلاح موجودی مشخص نیست. " +
                    "پیش از ارسال مجدد، گردش انبار را بررسی کنید.";
            }

            // ======================================
            // Unexpected Error
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected AdjustStock error. " +
                    "InventoryId: {InventoryId}, " +
                    "OperationId: {OperationId}",
                    model.WarehouseInventoryId,
                    model.OperationId);

                TempData["ErrorMessage"] =
                    "خطایی هنگام اصلاح موجودی رخ داد. " +
                    "پیش از تلاش مجدد، گردش انبار را بررسی کنید.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // GET: Warehouse Inventory Transaction History
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> TransactionHistory(
            int warehouseInventoryId,
            CancellationToken ct)
        {
            // ======================================
            // Validate Inventory Identification
            // ======================================

            if (warehouseInventoryId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "شناسه رکورد موجودی انبار معتبر نیست."
                });
            }


            // ======================================
            // Load Warehouse Inventory Information
            // ======================================

            // محصولات منتشرنشده باید در گزارش مدیریتی
            // قابل مشاهده باشند.
            //
            // رکوردهای حذف‌شده و ارتباطات حذف‌شده
            // در این نسخه از گزارش پذیرفته نمی‌شوند.

            var inventory = await _db.WarehouseInventories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Id == warehouseInventoryId &&
                    !x.IsDeleted &&
                    !x.Warehouse.IsDeleted &&
                    !x.ProductVariant.IsDeleted &&
                    !x.ProductVariant.Product.IsDeleted)
                .Select(x => new
                {
                    x.Id,

                    WarehouseId = x.WarehouseId,

                    WarehouseCode = x.Warehouse.Code,

                    WarehouseTitle = x.Warehouse.Title,

                    ProductVariantId = x.ProductVariantId,

                    SKU = x.ProductVariant.SKU,

                    ProductTitle = x.ProductVariant.Product.Title,

                    CurrentStock = x.Stock,

                    ReservedStock = x.ReservedStock
                })
                .SingleOrDefaultAsync(ct);


            // ======================================
            // Inventory Not Found
            // ======================================

            if (inventory == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "رکورد موجودی انتخاب‌شده یافت نشد."
                });
            }


            // ======================================
            // Load Last 20 Inventory Transactions
            // ======================================

            // گردش‌ها Append-Only هستند.
            //
            // IgnoreQueryFilters برای مشاهده تاریخچه
            // کامل رکوردهای ثبت‌شده استفاده می‌شود.
            //
            // هیچ تغییری در داده‌ها انجام نمی‌شود.

            var transactions = await _db.InventoryTransactions
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.WarehouseInventoryId == warehouseInventoryId)
                .OrderByDescending(x => x.TransactionDate)
                .ThenByDescending(x => x.Id)
                .Take(20)
                .Select(x => new
                {
                    x.Id,

                    x.TransactionNumber,

                    x.TransactionType,

                    x.TransactionDate,

                    x.StockBefore,

                    x.StockChange,

                    x.StockAfter,

                    x.ReservedStockBefore,

                    x.ReservedStockChange,

                    x.ReservedStockAfter,

                    x.UnitCost,

                    x.AverageCostBefore,

                    x.AverageCostAfter,

                    x.ReferenceNumber,

                    x.Description,

                    x.InternalNotes,

                    x.PerformedByUserName
                })
                .ToListAsync(ct);


            // ======================================
            // Prepare Transaction History Response
            // ======================================

            var history = transactions
                .Select(x => new
                {
                    TransactionId = x.Id,

                    x.TransactionNumber,

                    TransactionType = x.TransactionType.ToString(),

                    x.TransactionDate,

                    x.StockBefore,

                    x.StockChange,

                    x.StockAfter,

                    x.ReservedStockBefore,

                    x.ReservedStockChange,

                    x.ReservedStockAfter,

                    x.UnitCost,

                    x.AverageCostBefore,

                    x.AverageCostAfter,

                    x.ReferenceNumber,

                    x.Description,

                    x.InternalNotes,

                    x.PerformedByUserName
                })
                .ToList();


            // ======================================
            // Return JSON Result
            // ======================================

            return Json(new
            {
                success = true,

                warehouseInventoryId = inventory.Id,

                warehouseId = inventory.WarehouseId,

                warehouseCode = inventory.WarehouseCode,

                warehouseTitle = inventory.WarehouseTitle,

                productVariantId = inventory.ProductVariantId,

                sku = inventory.SKU,

                productTitle = inventory.ProductTitle,

                currentStock = inventory.CurrentStock,

                reservedStock = inventory.ReservedStock,

                availableStock =
                    inventory.CurrentStock - inventory.ReservedStock,

                transactions = history
            });
        }

        // ==========================================
        // POST: Update Warehouse Stock Alerts
        // ==========================================

        // ==========================================
        // POST: Update Warehouse Stock Alerts
        // D.14.11.1.5.4.2.1 - TD-06.2
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStockAlerts(
            WarehouseStockAlertSettingsViewModel model,
            CancellationToken ct)
        {
            // ==========================================
            // Validate Current Actor Identity
            // ==========================================

            var actorIdClaim = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(actorIdClaim, out var actorUserId) ||
                actorUserId <= 0)
            {
                return Forbid();
            }

            // ======================================
            // Validate Model
            // ======================================

            if (model == null || !ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات تنظیمات هشدار موجودی معتبر نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate Alert Rules
            // ======================================

            if (model.EnableStockAlerts &&
                model.ReorderPoint > model.LowStockThreshold)
            {
                TempData["ErrorMessage"] =
                    "نقطه سفارش نباید از آستانه هشدار موجودی کم بیشتر باشد.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Validate RowVersion
            // ======================================

            if (string.IsNullOrWhiteSpace(model.ExpectedRowVersion))
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion = Convert.FromBase64String(
                    model.ExpectedRowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    TempData["ErrorMessage"] =
                        "نسخه رکورد موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return RedirectToAction(nameof(Index));
            }

            // ======================================
            // Update Settings
            // ======================================

            try
            {
                var inventory = await _db.WarehouseInventories
                    .IgnoreQueryFilters()
                    .Include(x => x.Warehouse)
                    .Include(x => x.ProductVariant)
                        .ThenInclude(x => x.Product)
                    .SingleOrDefaultAsync(
                        x => x.Id == model.WarehouseInventoryId,
                        ct);

                if (inventory == null ||
                    inventory.IsDeleted ||
                    !inventory.IsActive ||
                    inventory.Warehouse.IsDeleted ||
                    inventory.ProductVariant.IsDeleted ||
                    inventory.ProductVariant.Product.IsDeleted)
                {
                    TempData["ErrorMessage"] =
                        "رکورد موجودی انتخاب‌شده معتبر نیست.";

                    return RedirectToAction(nameof(Index));
                }

                // ==================================
                // Validate Current Record Version
                // ==================================

                if (inventory.RowVersion == null ||
                    !System.Linq.Enumerable.SequenceEqual(
                        inventory.RowVersion,
                        expectedRowVersion))
                {
                    _logger.LogWarning(
                        "Stock alert stale record detected. " +
                        "InventoryId: {InventoryId}, " +
                        "ActorUserId: {ActorUserId}",
                        inventory.Id,
                        actorUserId);

                    TempData["ErrorMessage"] =
                        "اطلاعات موجودی توسط کاربر دیگری تغییر کرده است. " +
                        "صفحه را مجدداً بارگذاری کنید.";

                    return RedirectToAction(nameof(Index));
                }

                // ==================================
                // Capture Previous Configuration
                // ==================================

                var oldEnableStockAlerts =
                    inventory.EnableStockAlerts;

                var oldLowStockThreshold =
                    inventory.LowStockThreshold;

                var oldReorderPoint =
                    inventory.ReorderPoint;

                // ==================================
                // Detect Configuration Changes
                // ==================================

                bool hasChanges =
                    oldEnableStockAlerts != model.EnableStockAlerts ||
                    oldLowStockThreshold != model.LowStockThreshold ||
                    oldReorderPoint != model.ReorderPoint;

                if (!hasChanges)
                {
                    TempData["InfoMessage"] =
                        "تغییری در تنظیمات هشدار موجودی ایجاد نشده است.";

                    return RedirectToAction(nameof(Index));
                }

                // ==================================
                // Optimistic Concurrency
                // ==================================

                _db.Entry(inventory)
                    .Property(x => x.RowVersion)
                    .OriginalValue = expectedRowVersion;

                // ==================================
                // Apply Alert Settings
                // ==================================

                inventory.EnableStockAlerts =
                    model.EnableStockAlerts;

                inventory.LowStockThreshold =
                    model.LowStockThreshold;

                inventory.ReorderPoint =
                    model.ReorderPoint;

                // Stock / ReservedStock remain unchanged.

                // ==================================
                // Persist Changes
                // ==================================

                await _db.SaveChangesAsync(ct);

                // ==================================
                // Stock Alerts Configuration Audit
                // Structured Logging
                // ==================================

                _logger.LogInformation(
                    "Stock alert configuration updated. " +

                    "EventName: {EventName}, " +

                    "ActorUserId: {ActorUserId}, " +

                    "InventoryId: {InventoryId}, " +

                    "WarehouseId: {WarehouseId}, " +

                    "ProductVariantId: {ProductVariantId}, " +

                    "ChangedAtUtc: {ChangedAtUtc}, " +

                    "OldEnableStockAlerts: {OldEnableStockAlerts}, " +

                    "NewEnableStockAlerts: {NewEnableStockAlerts}, " +

                    "OldLowStockThreshold: {OldLowStockThreshold}, " +

                    "NewLowStockThreshold: {NewLowStockThreshold}, " +

                    "OldReorderPoint: {OldReorderPoint}, " +

                    "NewReorderPoint: {NewReorderPoint}",

                    "WarehouseStockAlertsUpdated",

                    actorUserId,

                    inventory.Id,

                    inventory.Warehouse.Id,

                    inventory.ProductVariant.Id,

                    DateTime.UtcNow,

                    oldEnableStockAlerts,

                    inventory.EnableStockAlerts,

                    oldLowStockThreshold,

                    inventory.LowStockThreshold,

                    oldReorderPoint,

                    inventory.ReorderPoint);

                // ==================================
                // Success Notification
                // ==================================

                TempData["SuccessMessage"] =
                    "تنظیمات هشدار موجودی و نقطه سفارش با موفقیت ذخیره شد.";
            }

            // ======================================
            // Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Stock alert concurrency conflict. " +
                    "InventoryId: {InventoryId}, " +
                    "ActorUserId: {ActorUserId}",
                    model.WarehouseInventoryId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "اطلاعات موجودی توسط کاربر دیگری تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";
            }

            // ======================================
            // Database Error
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Stock alert database error. " +
                    "InventoryId: {InventoryId}, " +
                    "ActorUserId: {ActorUserId}",
                    model.WarehouseInventoryId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطا در ذخیره تنظیمات هشدار موجودی.";
            }

            // ======================================
            // Unexpected Error
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected stock alert error. " +
                    "InventoryId: {InventoryId}, " +
                    "ActorUserId: {ActorUserId}",
                    model.WarehouseInventoryId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطای غیرمنتظره هنگام ذخیره تنظیمات هشدار موجودی.";
            }

            return RedirectToAction(nameof(Index));
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> UpdateStockAlerts(
        //    WarehouseStockAlertSettingsViewModel model,
        //    CancellationToken ct)
        //{
        //    // ==========================================
        //    // Validate Current Actor Identity
        //    // ==========================================

        //    var actorIdClaim = User.FindFirst(
        //        System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        //    if (!int.TryParse(actorIdClaim, out var actorUserId) ||
        //        actorUserId <= 0)
        //    {
        //        return Forbid();
        //    }
        //    // ======================================
        //    // Validate Model
        //    // ======================================

        //    if (model == null || !ModelState.IsValid)
        //    {
        //        TempData["ErrorMessage"] =
        //            "اطلاعات تنظیمات هشدار موجودی معتبر نیست.";

        //        return RedirectToAction(nameof(Index));
        //    }

        //    // ======================================
        //    // Validate Alert Rules
        //    // ======================================

        //    if (model.EnableStockAlerts &&
        //        model.ReorderPoint > model.LowStockThreshold)
        //    {
        //        TempData["ErrorMessage"] =
        //            "نقطه سفارش نباید از آستانه هشدار موجودی کم بیشتر باشد.";

        //        return RedirectToAction(nameof(Index));
        //    }

        //    // ======================================
        //    // Validate RowVersion
        //    // ======================================

        //    byte[] expectedRowVersion;

        //    try
        //    {
        //        expectedRowVersion = Convert.FromBase64String(
        //            model.ExpectedRowVersion);

        //        if (expectedRowVersion.Length != 8)
        //        {
        //            TempData["ErrorMessage"] =
        //                "نسخه رکورد موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

        //            return RedirectToAction(nameof(Index));
        //        }
        //    }
        //    catch (FormatException)
        //    {
        //        TempData["ErrorMessage"] =
        //            "نسخه رکورد موجودی معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

        //        return RedirectToAction(nameof(Index));
        //    }

        //    // ======================================
        //    // Update Settings
        //    // ======================================

        //    try
        //    {
        //        var inventory = await _db.WarehouseInventories
        //            .IgnoreQueryFilters()
        //            .Include(x => x.Warehouse)
        //            .Include(x => x.ProductVariant)
        //                .ThenInclude(x => x.Product)
        //            .SingleOrDefaultAsync(
        //                x => x.Id == model.WarehouseInventoryId,
        //                ct);

        //        if (inventory == null ||
        //            inventory.IsDeleted ||
        //            !inventory.IsActive ||
        //            inventory.Warehouse.IsDeleted ||
        //            inventory.ProductVariant.IsDeleted ||
        //            inventory.ProductVariant.Product.IsDeleted)
        //        {
        //            TempData["ErrorMessage"] =
        //                "رکورد موجودی انتخاب‌شده معتبر نیست.";

        //            return RedirectToAction(nameof(Index));
        //        }

        //        // ==================================
        //        // Optimistic Concurrency
        //        // ==================================

        //        _db.Entry(inventory)
        //            .Property(x => x.RowVersion)
        //            .OriginalValue = expectedRowVersion;

        //        // ==================================
        //        // Apply Alert Settings
        //        // ==================================

        //        inventory.EnableStockAlerts =
        //            model.EnableStockAlerts;

        //        inventory.LowStockThreshold =
        //            model.LowStockThreshold;

        //        inventory.ReorderPoint =
        //            model.ReorderPoint;

        //        // Stock / ReservedStock remain unchanged.

        //        // ==================================
        //        // Persist Changes
        //        // ==================================

        //        await _db.SaveChangesAsync(ct);

        //        TempData["SuccessMessage"] =
        //            "تنظیمات هشدار موجودی و نقطه سفارش با موفقیت ذخیره شد.";
        //    }

        //    // ======================================
        //    // Concurrency Conflict
        //    // ======================================

        //    catch (DbUpdateConcurrencyException ex)
        //    {
        //        _logger.LogWarning(
        //            ex,
        //            "Stock alert concurrency conflict. InventoryId: {InventoryId}",
        //            model.WarehouseInventoryId);

        //        TempData["ErrorMessage"] =
        //            "اطلاعات موجودی توسط کاربر دیگری تغییر کرده است. " +
        //            "صفحه را مجدداً بارگذاری کنید.";
        //    }

        //    // ======================================
        //    // Database Error
        //    // ======================================

        //    catch (DbUpdateException ex)
        //    {
        //        _logger.LogError(
        //            ex,
        //            "Stock alert database error. InventoryId: {InventoryId}",
        //            model.WarehouseInventoryId);

        //        TempData["ErrorMessage"] =
        //            "خطا در ذخیره تنظیمات هشدار موجودی.";
        //    }

        //    // ======================================
        //    // Unexpected Error
        //    // ======================================

        //    catch (Exception ex) when (
        //        ex is not OperationCanceledException)
        //    {
        //        _logger.LogError(
        //            ex,
        //            "Unexpected stock alert error. InventoryId: {InventoryId}",
        //            model.WarehouseInventoryId);

        //        TempData["ErrorMessage"] =
        //            "خطای غیرمنتظره هنگام ذخیره تنظیمات هشدار موجودی.";
        //    }

        //    return RedirectToAction(nameof(Index));
        //}

        // ==========================================
        // Load Page Data
        // ==========================================

        private async Task LoadPageDataAsync(
            CancellationToken ct)
        {
            // ======================================
            // Available Warehouses
            // ======================================

            var warehouses = await _db.Warehouses
                .AsNoTracking()
                .Where(x =>
                    x.IsActive &&
                    !x.IsDeleted &&
                    x.OperationalStatus ==
                        WarehouseOperationalStatus.Operational &&
                    x.AllowStockIn)
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.DisplayOrder)
                .ThenBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.Code,
                    x.Title,
                    x.IsDefault
                })
                .ToListAsync(ct);


            ViewBag.WarehouseOptions = warehouses
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),

                    Text = x.Title + " (" + x.Code + ")" +
                           (x.IsDefault ? " - پیش‌فرض" : "")
                })
                .ToList();


            // ======================================
            // Available Product Variants
            // ======================================

            // محصولات منتشرنشده نیز برای آماده‌سازی
            // موجودی اولیه قابل انتخاب هستند.
            // محصولات و تنوع‌های حذف‌شده مجاز نیستند.

            var variants = await _db.ProductVariants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(x => x.Product)
                .Where(x =>
                    x.IsActive &&
                    !x.IsDeleted &&
                    x.Product != null &&
                    !x.Product.IsDeleted)
                .OrderBy(x => x.ProductId)
                .ThenBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.SKU,
                    ProductTitle = x.Product.Title
                })
                .ToListAsync(ct);


            ViewBag.VariantOptions = variants
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),

                    Text = x.SKU + " — " + x.ProductTitle
                })
                .ToList();


            // ======================================
            // Existing Warehouse Inventory Records
            // ======================================

            var existingInventories =
                await _db.WarehouseInventories
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Include(x => x.Warehouse)
                    .Include(x => x.ProductVariant)
                        .ThenInclude(x => x.Product)
                    .Where(x =>
                        !x.IsDeleted &&
                        !x.Warehouse.IsDeleted &&
                        !x.ProductVariant.IsDeleted &&
                        !x.ProductVariant.Product.IsDeleted)
                    .OrderBy(x => x.WarehouseId)
                    .ThenBy(x => x.ProductVariantId)
                    .ToListAsync(ct);


            ViewBag.ExistingInventories = existingInventories;

            // ==========================================
            // Inventories With Existing Transaction History
            // ==========================================

            var inventoryIdsWithHistory =
                await _db.InventoryTransactions
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Select(x => x.WarehouseInventoryId)
                    .Distinct()
                    .ToListAsync(ct);

            ViewBag.InventoryIdsWithHistory =
                inventoryIdsWithHistory.ToHashSet();
        }
    }
}
