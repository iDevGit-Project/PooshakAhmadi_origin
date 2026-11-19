using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Infrastructure.Pricing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Inventory
{
    public sealed partial class CentralInventoryService
    {
        // ==========================================
        // Reevaluate Smart Pricing For One Variant
        // ==========================================

        private Task ReevaluateSmartPricingAsync(
            ApplicationDbContext db,
            int productVariantId,
            CancellationToken ct)
        {
            return ReevaluateSmartPricingAsync(
                db,
                new[] { productVariantId },
                ct);
        }


        // ==========================================
        // Reevaluate Smart Pricing For Multiple Variants
        // ==========================================

        private async Task ReevaluateSmartPricingAsync(
            ApplicationDbContext db,
            IEnumerable<int> productVariantIds,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(
                productVariantIds);

            var variantIds = productVariantIds
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            if (variantIds.Length == 0)
            {
                return;
            }

            if (variantIds.Any(x => x <= 0))
            {
                throw new ArgumentException(
                    "شناسه تنوع کالا نامعتبر است.");
            }


            // ======================================
            // Resolve Affected Products
            // ======================================

            var productIds = await db.ProductVariants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => variantIds.Contains(x.Id))
                .Select(x => x.ProductId)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(ct);


            // ======================================
            // Resolve Smart Pricing Engine
            // ======================================

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var engine = scope.ServiceProvider
                .GetRequiredService<
                    InventoryBasedPricingEngine>();


            // ======================================
            // Evaluate Within Existing Transaction
            // ======================================

            foreach (int productId in productIds)
            {
                ct.ThrowIfCancellationRequested();

                await engine.EvaluateInTransactionAsync(
                    db,
                    productId,
                    ct);
            }
        }
    }
}
