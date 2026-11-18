using System;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Application.Pricing
{
    // Pure calculation: no SQL, state mutation, cascading discounts or rounding drift.
    public static class AutomaticMarkdownCalculator
    {
        public static decimal? Calculate(decimal listPrice, decimal manualPrice,
            decimal? costFloor, AutomaticDiscountAction action, decimal? value,
            bool belowCostApproved)
        {
            if (listPrice <= 0 || manualPrice < 0 || manualPrice > listPrice ||
                !costFloor.HasValue || costFloor.Value < 0)
                return null;

            decimal? candidate = action switch
            {
                AutomaticDiscountAction.PercentageDiscount when value is > 0 and < 100
                    => listPrice * (1 - value.Value / 100m),
                AutomaticDiscountAction.FixedAmountDiscount when value > 0
                    => listPrice - value.Value,
                AutomaticDiscountAction.FixedSalePrice when value > 0 => value.Value,
                AutomaticDiscountAction.SellAtCost when value is null => costFloor.Value,
                AutomaticDiscountAction.BelowCostPercentage when belowCostApproved && value is > 0 and < 100
                    => costFloor.Value * (1 - value.Value / 100m),
                _ => null
            };
            if (!candidate.HasValue) return null;
            var rounded = decimal.Round(candidate.Value, 2, MidpointRounding.AwayFromZero);
            if (rounded <= 0 || rounded >= manualPrice || rounded >= listPrice) return null;
            if (rounded < costFloor.Value && !belowCostApproved) return null;
            return rounded;
        }
    }
}
