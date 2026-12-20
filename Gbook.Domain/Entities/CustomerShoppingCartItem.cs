using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class CustomerShoppingCartItem : BaseEntity
    {
        // ==========================================
        // Shopping Cart Relation
        // ==========================================

        public int CustomerShoppingCartId { get; set; }

        public CustomerShoppingCart CustomerShoppingCart
        { get; set; } = null!;


        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int? ProductVariantId { get; set; }
        public int? SalePackId { get; set; }
        public ProductSalePack? SalePack { get; set; }
        public PooshakAhmadi.Domain.Enums.SaleMode SaleMode { get; set; } =
            PooshakAhmadi.Domain.Enums.SaleMode.Retail;

        public ProductVariant? ProductVariant { get; set; }


        // ==========================================
        // Quantity
        // ==========================================

        public int Quantity { get; set; } = 1;


        // ==========================================
        // Activity Tracking
        // ==========================================

        public DateTime AddedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? LastQuantityUpdateAt { get; set; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsAvailableForCart =>
            IsActive &&
            !IsDeleted &&
            Quantity > 0;
    }
}
