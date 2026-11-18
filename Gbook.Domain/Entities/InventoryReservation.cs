using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class InventoryReservation : BaseEntity
    {
        // ==========================================
        // Warehouse Inventory Relation
        // ==========================================

        public int WarehouseInventoryId { get; set; }

        public WarehouseInventory WarehouseInventory
        { get; set; } = null!;


        // ==========================================
        // Reservation Identification
        // ==========================================

        [Required(ErrorMessage = "شماره رزرو الزامی است")]
        [MaxLength(100)]
        public string ReservationNumber { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = string.Empty;


        // شناسه مشترک رزروهای مربوط به یک سفارش
        public Guid? ReservationGroupId { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        public InventoryReferenceType ReferenceType
        { get; set; } = InventoryReferenceType.OnlineOrder;


        public int? ReferenceId { get; set; }


        [MaxLength(150)]
        public string? ReferenceNumber { get; set; }


        // ==========================================
        // Reservation Quantity
        // ==========================================

        [Range(1, int.MaxValue,
            ErrorMessage = "تعداد کالای رزروشده باید بیشتر از صفر باشد")]
        public int Quantity { get; set; }


        // ==========================================
        // Reservation Status
        // ==========================================

        public InventoryReservationStatus Status
        { get; set; } = InventoryReservationStatus.Active;


        // ==========================================
        // Reservation Dates
        // ==========================================

        public DateTime ReservedAt { get; set; }
            = DateTime.UtcNow;


        public DateTime ExpiresAt { get; set; }


        public DateTime? CommittedAt { get; set; }


        public DateTime? ReleasedAt { get; set; }


        public DateTime? ExpiredAt { get; set; }


        public DateTime? CancelledAt { get; set; }


        public DateTime? LastExtendedAt { get; set; }


        // ==========================================
        // User Information
        // ==========================================

        public int? ReservedByUserId { get; set; }


        public ApplicationUser? ReservedByUser
        { get; set; }


        // ==========================================
        // Product Snapshot
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string ProductSKU { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(300)]
        public string ProductTitle { get; set; }
            = string.Empty;


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(1000)]
        public string? Description { get; set; }


        [MaxLength(1000)]
        public string? CompletionReason { get; set; }


        [MaxLength(2000)]
        public string? InternalNotes { get; set; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsReservationActive =>
            Status == InventoryReservationStatus.Active &&
            ExpiresAt > DateTime.UtcNow;


        [NotMapped]
        public bool IsExpired =>
            Status == InventoryReservationStatus.Active &&
            ExpiresAt <= DateTime.UtcNow;


        [NotMapped]
        public bool IsCommitted =>
            Status == InventoryReservationStatus.Committed;


        [NotMapped]
        public bool IsCompleted =>
            Status == InventoryReservationStatus.Committed ||
            Status == InventoryReservationStatus.Released ||
            Status == InventoryReservationStatus.Expired ||
            Status == InventoryReservationStatus.Cancelled;


        [NotMapped]
        public TimeSpan RemainingTime =>
            IsReservationActive
                ? ExpiresAt - DateTime.UtcNow
                : TimeSpan.Zero;
    }
}
