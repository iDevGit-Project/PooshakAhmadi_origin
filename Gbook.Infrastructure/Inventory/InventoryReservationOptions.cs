using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Inventory
{
    public sealed class InventoryReservationOptions
    {
        // ==========================================
        // Reservation Duration
        // ==========================================

        public TimeSpan ReservationDuration { get; set; }
            = TimeSpan.FromMinutes(15);


        // ==========================================
        // Background Expiration
        // ==========================================

        public bool EnableBackgroundExpiration { get; set; }
            = false;

        public TimeSpan ExpirationCheckInterval { get; set; }
            = TimeSpan.FromMinutes(1);


        // ==========================================
        // Batch Processing
        // ==========================================

        public int ExpirationBatchSize { get; set; }
            = 100;
    }
}
