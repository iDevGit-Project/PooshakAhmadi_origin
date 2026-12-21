#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record InventoryReservationResult
    {
        public int ReservationId { get; init; }

        public string ReservationNumber { get; init; }
            = string.Empty;

        public Guid? ReservationGroupId { get; init; }


        // ==========================================
        // Inventory Information
        // ==========================================

        public int WarehouseInventoryId { get; init; }

        public int WarehouseId { get; init; }

        public int ProductVariantId { get; init; }

        public int Quantity { get; init; }


        // ==========================================
        // Reservation Status
        // ==========================================

        public InventoryReservationStatus Status
        { get; init; }


        // ==========================================
        // Reservation Dates
        // ==========================================

        public DateTime ReservedAt { get; init; }

        public DateTime ExpiresAt { get; init; }

        public DateTime? CommittedAt { get; init; }

        public DateTime? ReleasedAt { get; init; }

        public DateTime? CancelledAt { get; init; }

        public DateTime? ExpiredAt { get; init; }


        // ==========================================
        // Operation Information
        // ==========================================

        public bool IsDuplicateOperation { get; init; }

        public byte[]? RowVersion { get; init; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        public bool IsActive =>
            Status == InventoryReservationStatus.Active &&
            ExpiresAt > DateTime.UtcNow;

        public TimeSpan RemainingTime
        {
            get
            {
                var now = DateTime.UtcNow;

                return Status ==
                           InventoryReservationStatus.Active &&
                       ExpiresAt > now

                    ? ExpiresAt - now

                    : TimeSpan.Zero;
            }
        }
    }
}
