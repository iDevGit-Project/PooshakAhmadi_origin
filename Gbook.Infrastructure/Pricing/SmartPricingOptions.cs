using System;

namespace PooshakAhmadi.Infrastructure.Pricing
{
    public sealed class SmartPricingOptions
    {
        // Match these to the actual Identity roles before production use.
        public string[] ManagerRoles { get; set; } = new[] { "Admin", "SuperAdmin" };
        public bool EnableBackgroundReconciliation { get; set; } = false;
        public TimeSpan ReconciliationInterval { get; set; } = TimeSpan.FromMinutes(5);
        public int PageSize { get; set; } = 100;
    }
}
