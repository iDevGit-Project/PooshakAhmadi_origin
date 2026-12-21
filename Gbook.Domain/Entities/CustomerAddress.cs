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
    public class CustomerAddress : BaseEntity
    {
        // ==========================================
        // Customer Relation
        // ==========================================

        public int CustomerId { get; set; }

        public Customer Customer { get; set; }
            = null!;


        // ==========================================
        // Address Classification
        // ==========================================

        public CustomerAddressType AddressType { get; set; }
            = CustomerAddressType.Home;

        [Required]
        [MaxLength(100)]
        public string Title { get; set; }
            = string.Empty;

        public bool IsDefault { get; set; }
            = false;


        // ==========================================
        // Recipient Information
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string RecipientFirstName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string RecipientLastName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(20)]
        public string RecipientMobileNumber { get; set; }
            = string.Empty;


        // ==========================================
        // Geographic Information
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string Country { get; set; }
            = "ایران";

        [Required]
        [MaxLength(100)]
        public string Province { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string City { get; set; }
            = string.Empty;

        [MaxLength(100)]
#nullable enable annotations
        public string? District { get; set; }
#nullable restore annotations


        // ==========================================
        // Postal Address
        // ==========================================

        [Required]
        [MaxLength(1000)]
        public string AddressLine { get; set; }
            = string.Empty;

        [MaxLength(20)]
#nullable enable annotations
        public string? BuildingNumber { get; set; }
#nullable restore annotations

        [MaxLength(20)]
#nullable enable annotations
        public string? UnitNumber { get; set; }
#nullable restore annotations

        [MaxLength(20)]
#nullable enable annotations
        public string? Floor { get; set; }
#nullable restore annotations

        [MaxLength(10)]
#nullable enable annotations
        public string? PostalCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Geographic Coordinates
        // ==========================================

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(500)]
#nullable enable annotations
        public string? DeliveryInstructions { get; set; }
#nullable restore annotations


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public string RecipientFullName =>
            $"{RecipientFirstName} {RecipientLastName}".Trim();

        [NotMapped]
        public string FullAddress =>
            $"{Country}، {Province}، {City}، {AddressLine}";
    }
}
