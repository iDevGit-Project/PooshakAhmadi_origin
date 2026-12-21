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
    public class Customer : BaseEntity
    {
        public bool IsWholesaleApproved { get; set; }

        // ==========================================
        // Customer Identification
        // ==========================================

        [Required]
        [MaxLength(50)]
        public string CustomerCode { get; set; }
            = string.Empty;

        public CustomerType CustomerType { get; set; }
            = CustomerType.Individual;


        // ==========================================
        // Identity Integration
        // ==========================================

        public int? UserId { get; set; }

#nullable enable annotations
        public ApplicationUser? User { get; set; }
#nullable restore annotations


        // ==========================================
        // Personal Information
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; }
            = string.Empty;

        public CustomerGender Gender { get; set; }
            = CustomerGender.Unspecified;

        public DateTime? BirthDate { get; set; }

        [MaxLength(10)]
#nullable enable annotations
        public string? NationalCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Contact Information
        // ==========================================

        [MaxLength(20)]
#nullable enable annotations
        public string? MobileNumber { get; set; }
#nullable restore annotations

        [MaxLength(20)]
#nullable enable annotations
        public string? PhoneNumber { get; set; }
#nullable restore annotations

        [EmailAddress]
        [MaxLength(250)]
#nullable enable annotations
        public string? Email { get; set; }
#nullable restore annotations


        // ==========================================
        // Corporate Information
        // ==========================================

        [MaxLength(250)]
#nullable enable annotations
        public string? CompanyName { get; set; }
#nullable restore annotations

        [MaxLength(20)]
#nullable enable annotations
        public string? CompanyNationalId { get; set; }
#nullable restore annotations

        [MaxLength(30)]
#nullable enable annotations
        public string? EconomicCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Customer Activity
        // ==========================================

        public DateTime? LastOrderAt { get; set; }

        public bool AllowMarketingSms { get; set; }
            = false;

        public bool AllowMarketingEmail { get; set; }
            = false;


        // ==========================================
        // Holoo Accounting Integration
        // ==========================================

        [MaxLength(100)]
#nullable enable annotations
        public string? HolooCustomerCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public string FullName =>
            $"{FirstName} {LastName}".Trim();

        [NotMapped]
        public bool HasUserAccount =>
            UserId.HasValue;

        [NotMapped]
        public string DisplayName =>
            CustomerType == CustomerType.Corporate &&
            !string.IsNullOrWhiteSpace(CompanyName)
                ? CompanyName
                : FullName;


        // ==========================================
        // Navigation Properties
        // ==========================================

        public ICollection<CustomerAddress> Addresses
        { get; set; } = new List<CustomerAddress>();
    }
}
