using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Application.Pricing
{
    // ==========================================
    // Smart Pricing Result
    // ==========================================

    public sealed record SmartPriceResult(
        int ProductVariantId,
        int? WarehouseInventoryId,
        PriceScope Scope,
        decimal ListPrice,
        decimal ManualPrice,
        decimal? AutomaticPrice,
        decimal FinalPrice,
        long PhysicalStock,
        long AvailableStock,
        bool CanSell,
        bool RequiresManualBelowCostApproval,
        int? AppliedRuleId,
        string Reason)
    {
        // ==========================================
        // Discount Information
        // ==========================================

        public bool IsDiscounted =>
            CanSell && FinalPrice < ListPrice;


        // ==========================================
        // Internal Financial Information
        // ==========================================

        public decimal? CostFloor { get; init; }


        public bool AutomaticBelowCostApproved
        { get; init; }

        public decimal? FestivalPrice { get; init; }

        public decimal RetailFinalPrice => FestivalPrice ?? FinalPrice;
    }

    // ==========================================
    // Inventory-Based Pricing Engine Interface
    // ==========================================

    public interface IInventoryBasedPricingEngine
    {
        // Preview online prices without reconciling discount state or recording history.
        Task<IReadOnlyList<SmartPriceResult>> PreviewOnlineAsync(
            int productId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SmartPriceResult>> EvaluateProductAsync(
            int productId,
            CancellationToken cancellationToken = default);


        Task ApproveBelowCostAsync(
            int ruleId,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default);


        Task RevokeBelowCostAsync(
            int ruleId,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default);


        Task SetSuppressionAsync(
            int stateId,
            bool suppressed,
            int actorUserId,
            byte[] expectedRowVersion,
            CancellationToken cancellationToken = default);
    }
}

//namespace PooshakAhmadi.Application.Pricing
//{
//    // A result is a point-in-time quote, not an order price guarantee.
//    public sealed record SmartPriceResult(
//        int ProductVariantId, int? WarehouseInventoryId, PriceScope Scope,
//        decimal ListPrice, decimal ManualPrice, decimal? AutomaticPrice,
//        decimal FinalPrice, long PhysicalStock, long AvailableStock,
//        bool CanSell, bool RequiresManualBelowCostApproval, int? AppliedRuleId, string Reason)
//    {
//        public bool IsDiscounted => CanSell && FinalPrice < ListPrice;
//    }

//    public interface IInventoryBasedPricingEngine
//    {
//        Task<IReadOnlyList<SmartPriceResult>> EvaluateProductAsync(
//            int productId, CancellationToken cancellationToken = default);

//        // actorUserId MUST come from the authenticated server-side principal.
//        Task ApproveBelowCostAsync(int ruleId, int actorUserId, byte[] expectedRowVersion,
//            CancellationToken cancellationToken = default);

//        Task RevokeBelowCostAsync(int ruleId, int actorUserId, byte[] expectedRowVersion,
//            CancellationToken cancellationToken = default);

//        Task SetSuppressionAsync(int stateId, bool suppressed, int actorUserId,
//            byte[] expectedRowVersion, CancellationToken cancellationToken = default);
//    }
//}
