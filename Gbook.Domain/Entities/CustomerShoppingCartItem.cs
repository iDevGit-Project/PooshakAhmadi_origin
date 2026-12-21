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
#nullable enable annotations
        public ProductSalePack? SalePack { get; set; }
#nullable restore annotations
        public PooshakAhmadi.Domain.Enums.SaleMode SaleMode { get; set; } =
            PooshakAhmadi.Domain.Enums.SaleMode.Retail;

#nullable enable annotations
        public ProductVariant? ProductVariant { get; set; }
#nullable restore annotations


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
