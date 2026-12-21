#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Pricing
{
    // ==========================================
    // Sales Channel Price Result
    // ==========================================

    public sealed record SalesChannelPriceResult(
        int ProductVariantId,
        SalesChannel Channel,
        decimal ListPrice,
        decimal FinalPrice,
        bool IsCustomPrice,
        bool IsAutomaticDiscountApplied,
        bool CanSell,
        long AvailableStock,
        string Reason)
    {
        public bool IsDiscounted =>
            CanSell && FinalPrice < ListPrice;


        public decimal DiscountAmount =>
            IsDiscounted
                ? ListPrice - FinalPrice
                : 0;


        public decimal DiscountPercentage =>
            IsDiscounted && ListPrice > 0

                ? Math.Round(
                    DiscountAmount / ListPrice * 100m,
                    2)

                : 0;
    }


    // ==========================================
    // Update Sales Channel Price Request
    // ==========================================

    public sealed record UpdateSalesChannelPriceRequest(
        int ProductVariantId,
        SalesChannel Channel,
        decimal Price,
        decimal? DiscountedPrice,
        bool UseCustomPrice,
        Guid OperationId,
        byte[]? ExpectedRowVersion,
        string? Reason);


    // ==========================================
    // Sales Channel Pricing Interface
    // ==========================================

    public interface ISalesChannelPricingService
    {
        Task<SalesChannelPriceResult> GetPriceAsync(
            int productId,
            int productVariantId,
            SalesChannel channel,
            CancellationToken cancellationToken = default);


        Task UpdatePriceAsync(
            UpdateSalesChannelPriceRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);
    }
}
