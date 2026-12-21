using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    //۴. بخش فروش و سفارشات (Sales)
    public class Order : BaseEntity
    {
        // ==========================================
        // Order Identification
        // ==========================================

        [Required]
        [MaxLength(50)]
        public string OrderNumber { get; set; }
            = string.Empty;

        public Guid CheckoutOperationId { get; set; }


        // ==========================================
        // Order Date
        // ==========================================

        public DateTime OrderDate { get; set; }
            = DateTime.UtcNow;


        // ==========================================
        // Customer Relation
        // ==========================================

        public int? CustomerId { get; set; }

#nullable enable annotations
        public Customer? Customer { get; set; }
#nullable restore annotations


        // ==========================================
        // Legacy Identity Relation
        // ==========================================

        public int? UserId { get; set; }

#nullable enable annotations
        public ApplicationUser? User { get; set; }
#nullable restore annotations


        // ==========================================
        // Shopping Cart Relation
        // ==========================================

        public int? CustomerShoppingCartId { get; set; }

#nullable enable annotations
        public CustomerShoppingCart? CustomerShoppingCart
#nullable restore annotations
        { get; set; }


        // ==========================================
        // Warehouse Relation
        // ==========================================

        public int? WarehouseId { get; set; }

#nullable enable annotations
        public Warehouse? Warehouse { get; set; }
#nullable restore annotations


        // ==========================================
        // Inventory Reservation
        // ==========================================

        public Guid? ReservationGroupId { get; set; }


        // ==========================================
        // Order Status
        // ==========================================

        public OrderStatus Status { get; set; }
            = OrderStatus.PendingPayment;

        public OrderPaymentStatus PaymentStatus { get; set; }
            = OrderPaymentStatus.NotStarted;


        // ==========================================
        // Legacy Payment Information
        // ==========================================

        public bool IsPaid { get; set; } = false;

        public DateTime? PaidAt { get; set; }


        // ==========================================
        // Financial Snapshot
        // ==========================================

        public decimal SubtotalAmount { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal ShippingAmount { get; set; }

        // Existing property is preserved.
        public decimal TotalAmount { get; set; }


        // ==========================================
        // Sales Channel
        // ==========================================

        public SalesChannel SalesChannel { get; set; }
            = SalesChannel.Cash;


        // ==========================================
        // Recipient Snapshot
        // ==========================================

        [Required]
        [MaxLength(200)]
        public string RecipientFullName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(20)]
        public string RecipientMobileNumber { get; set; }
            = string.Empty;


        // ==========================================
        // Shipping Address Snapshot
        // ==========================================

        [MaxLength(100)]
        public string ShippingCountry { get; set; }
            = "ایران";

        [Required]
        [MaxLength(100)]
        public string ShippingProvince { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ShippingCity { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string ShippingAddressLine { get; set; }
            = string.Empty;

        [MaxLength(10)]
#nullable enable annotations
        public string? ShippingPostalCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Shipping Information
        // ==========================================

        [MaxLength(100)]
#nullable enable annotations
        public string? TrackingCode { get; set; }
#nullable restore annotations

        [MaxLength(120)]
#nullable enable annotations
        public string? ShippingMethodName { get; set; }
#nullable restore annotations

        public DateTime? ShippedAt { get; set; }

        public DateTime? DeliveredAt { get; set; }


        // ==========================================
        // Cancellation
        // ==========================================

        public DateTime? CancelledAt { get; set; }

        [MaxLength(1000)]
#nullable enable annotations
        public string? CancellationReason { get; set; }
#nullable restore annotations


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? CustomerNote { get; set; }
#nullable restore annotations

        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Navigation Properties
        // ==========================================

        public ICollection<OrderItem> OrderItems
        { get; set; } = new List<OrderItem>();

        public ICollection<OrderStatusHistory> StatusHistories
        { get; set; } = new List<OrderStatusHistory>();


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsGuestOrder =>
            !CustomerId.HasValue &&
            !UserId.HasValue;

        [NotMapped]
        public bool HasReservation =>
            ReservationGroupId.HasValue;

        [NotMapped]
        public bool IsCompleted =>
            Status == OrderStatus.Delivered;
    }

    public class OrderItem : BaseEntity
    {
        public SaleMode SaleMode { get; set; } = SaleMode.Retail;
#nullable enable annotations
        public string? PackTitle { get; set; }
#nullable restore annotations
        public ICollection<OrderItemComponent> Components { get; set; } = new List<OrderItemComponent>();

        // ==========================================
        // Order Relation
        // ==========================================

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;


        // ==========================================
        // Product Relation
        // ==========================================

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;


        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int? ProductVariantId { get; set; }

#nullable enable annotations
        public ProductVariant? ProductVariant { get; set; }
#nullable restore annotations


        // ==========================================
        // Product Snapshot
        // ==========================================

        [Required]
        [MaxLength(250)]
        public string ProductTitle { get; set; }
            = string.Empty;

        [MaxLength(100)]
        public string SKU { get; set; }
            = string.Empty;

        [MaxLength(100)]
#nullable enable annotations
        public string? ColorTitle { get; set; }
#nullable restore annotations

        [MaxLength(100)]
#nullable enable annotations
        public string? SizeTitle { get; set; }
#nullable restore annotations


        // ==========================================
        // Quantity
        // ==========================================

        public int Quantity { get; set; }


        // ==========================================
        // Financial Snapshot
        // ==========================================

        public decimal UnitListPrice { get; set; }

        public decimal UnitDiscountAmount { get; set; }

        // Existing property is preserved.
        // Final unit price at checkout.
        public decimal Price { get; set; }


        // ==========================================
        // Line Financial Amounts
        // ==========================================

        public decimal LineSubtotal { get; set; }

        public decimal LineDiscountAmount { get; set; }

        public decimal LineTotal { get; set; }


        // ==========================================
        // Inventory Source
        // ==========================================

        public int? WarehouseInventoryId { get; set; }


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(500)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations
    }
}
