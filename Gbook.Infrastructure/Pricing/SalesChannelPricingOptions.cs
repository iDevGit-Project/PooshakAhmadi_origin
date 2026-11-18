using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Pricing
{
    public sealed class SalesChannelPricingOptions
    {
        // ==========================================
        // Contract-Based Pricing Policy
        // ==========================================

        public bool AllowIndependentOnlinePrices
        { get; set; } = false;
    }
}
