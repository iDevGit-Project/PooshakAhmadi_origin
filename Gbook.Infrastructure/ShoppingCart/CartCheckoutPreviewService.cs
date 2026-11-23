using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.ShoppingCart
{
    public sealed class CartCheckoutPreviewService
        : ICartCheckoutPreviewService
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly IShoppingCartService _cartService;

        private readonly ICentralInventoryService _inventoryService;

        // ==========================================
        // Constructor
        // ==========================================

        public CartCheckoutPreviewService(
            IShoppingCartService cartService,
            ICentralInventoryService inventoryService)
        {
            _cartService = cartService;
            _inventoryService = inventoryService;
        }

        // ==========================================
        // Prepare Checkout Preview
        // ==========================================

        public async Task<CheckoutPreviewResult> PrepareAsync(
            CartAccessContext access,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(access);

            // ======================================
            // Load Current Cart And Prices
            // ======================================

            var cart = await _cartService.GetCartAsync(
                access,
                cancellationToken);

            var warnings = new List<string>();

            // ======================================
            // Cart Not Found
            // ======================================

            if (cart == null)
            {
                warnings.Add(
                    "سبد خرید فعال برای مشتری یافت نشد.");

                return BuildResult(
                    null,
                    null,
                    false,
                    warnings);
            }

            // ======================================
            // Validate Cart Status
            // ======================================

            if (cart.Status != ShoppingCartStatus.Active)
            {
                warnings.Add(
                    "وضعیت سبد خرید برای ثبت سفارش معتبر نیست.");
            }

            if (cart.IsEmpty)
            {
                warnings.Add(
                    "سبد خرید خالی است.");
            }

            // ======================================
            // Validate Sales Channel
            // ======================================

            // The MVP demo currently uses ZarinPal.
            // SnappPay will be enabled after its
            // payment integration is implemented.

            if (cart.SalesChannel != SalesChannel.Cash)
            {
                warnings.Add(
                    "پرداخت اقساطی در نسخه فعلی Checkout " +
                    "هنوز فعال نشده است.");
            }

            // ======================================
            // Validate Product Prices And Stock
            // ======================================

            foreach (var item in cart.Items)
            {
                if (!item.IsPriceValid ||
                    !item.UnitFinalPrice.HasValue ||
                    item.UnitFinalPrice.Value <= 0)
                {
                    warnings.Add(
                        $"قیمت کالای «{item.ProductTitle}» معتبر نیست.");
                }

                if (!item.HasSufficientStock)
                {
                    warnings.Add(
                        $"موجودی کالای «{item.ProductTitle}» " +
                        "برای تعداد انتخاب‌شده کافی نیست.");
                }
            }

            // ======================================
            // Validate Financial Totals
            // ======================================

            bool financialValuesValid =
                cart.Subtotal.HasValue &&
                cart.TotalDiscount.HasValue &&
                cart.PayableAmount.HasValue &&
                cart.Subtotal.Value >= 0 &&
                cart.TotalDiscount.Value >= 0 &&
                cart.PayableAmount.Value > 0 &&
                cart.Subtotal.Value ==
                    cart.TotalDiscount.Value +
                    cart.PayableAmount.Value;

            if (!financialValuesValid && !cart.IsEmpty)
            {
                warnings.Add(
                    "جمع مبلغ سبد خرید معتبر نیست.");
            }

            // ======================================
            // Select Fulfillment Warehouse
            // ======================================

            FulfillmentResult? fulfillment = null;

            bool cartEligibleForFulfillment =
                cart.Status == ShoppingCartStatus.Active &&
                !cart.IsEmpty &&
                cart.AreAllPricesValid &&
                cart.AreAllItemsAvailable &&
                financialValuesValid &&
                cart.Items.All(x =>
                    x.IsPriceValid &&
                    x.HasSufficientStock);

            if (cartEligibleForFulfillment)
            {
                var fulfillmentItems = cart.Items
                    .Select(x => new FulfillmentItemRequest
                    {
                        ProductVariantId = x.ProductVariantId,
                        Quantity = x.Quantity
                    })
                    .ToArray();

                var request = new FulfillmentRequest
                {
                    Items = fulfillmentItems
                };

                fulfillment =
                    await _inventoryService
                        .SelectFulfillmentWarehouseAsync(
                            request,
                            cancellationToken);

                if (!fulfillment.IsSuccessful)
                {
                    warnings.Add(
                        fulfillment.Message ??
                        "هیچ انباری برای تأمین کامل سفارش یافت نشد.");
                }
            }

            // ======================================
            // Final Preview Decision
            // ======================================

            bool canProceed =
                warnings.Count == 0 &&
                cart.CanProceedToCheckout &&
                fulfillment?.IsSuccessful == true;

            return BuildResult(
                cart,
                fulfillment,
                canProceed,
                warnings);
        }

        // ==========================================
        // Build Checkout Result
        // ==========================================

        private static CheckoutPreviewResult BuildResult(
            CartSummaryResult? cart,
            FulfillmentResult? fulfillment,
            bool canProceed,
            IReadOnlyList<string> warnings)
        {
            return new CheckoutPreviewResult
            {
                Cart = cart,

                Fulfillment = fulfillment,

                CanProceed = canProceed,

                Subtotal = cart?.Subtotal,

                TotalDiscount = cart?.TotalDiscount,

                ItemsPayableAmount = cart?.PayableAmount,

                ShippingCostCalculated = false,

                Warnings = warnings.ToArray(),

                EvaluatedAt = DateTime.UtcNow
            };
        }
    }
}
