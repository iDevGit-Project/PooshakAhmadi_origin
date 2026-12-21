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
    public class CustomerShoppingCart : BaseEntity
    {
        // ==========================================
        // Customer Relation
        // ==========================================

        public int? CustomerId { get; set; }

#nullable enable annotations
        public Customer? Customer { get; set; }
#nullable restore annotations


        // ==========================================
        // Guest Cart Identification
        // ==========================================

        [MaxLength(64)]
#nullable enable annotations
        public string? GuestTokenHash { get; set; }
#nullable restore annotations


        // ==========================================
        // Shopping Cart Status
        // ==========================================

        public ShoppingCartStatus Status { get; set; }
            = ShoppingCartStatus.Active;


        // ==========================================
        // Sales Channel
        // ==========================================

        public SalesChannel SalesChannel { get; set; }
            = SalesChannel.Cash;


        // ==========================================
        // Cart Activity
        // ==========================================

        public DateTime LastActivityAt { get; set; }
            = DateTime.UtcNow;


        // ==========================================
        // Cart Completion
        // ==========================================

        public DateTime? ConvertedAt { get; set; }

        public DateTime? AbandonedAt { get; set; }


        // ==========================================
        // Navigation Properties
        // ==========================================

        public ICollection<CustomerShoppingCartItem> Items
        { get; set; }
            = new List<CustomerShoppingCartItem>();


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsGuestCart =>
            !CustomerId.HasValue;


        [NotMapped]
        public bool IsCustomerCart =>
            CustomerId.HasValue;


        [NotMapped]
        public bool IsOpen =>
            IsActive &&
            !IsDeleted &&
            Status == ShoppingCartStatus.Active;


        [NotMapped]
        public int TotalItemsCount
        {
            get
            {
                int total = 0;

                foreach (var item in Items)
                {
                    if (item.IsActive && !item.IsDeleted)
                    {
                        total = checked(total + item.Quantity);
                    }
                }

                return total;
            }
        }
    }
}
