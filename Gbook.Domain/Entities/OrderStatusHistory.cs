using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class OrderStatusHistory : BaseEntity
    {
        // ==========================================
        // Order Relation
        // ==========================================

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;


        // ==========================================
        // Previous & New Status
        // ==========================================

        public OrderStatus? PreviousStatus { get; set; }

        public OrderStatus NewStatus { get; set; }


        // ==========================================
        // Change Information
        // ==========================================

        public DateTime ChangedAt { get; set; }
            = DateTime.UtcNow;

        public int? ChangedByUserId { get; set; }

        [MaxLength(200)]
#nullable enable annotations
        public string? ChangedByUserName { get; set; }
#nullable restore annotations


        // ==========================================
        // Description
        // ==========================================

        [MaxLength(1000)]
#nullable enable annotations
        public string? Reason { get; set; }
#nullable restore annotations


        // ==========================================
        // Additional Information
        // ==========================================

        public bool IsSystemGenerated { get; set; }
            = false;
    }
}
