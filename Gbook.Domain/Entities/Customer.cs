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

        public ApplicationUser? User { get; set; }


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
        public string? NationalCode { get; set; }


        // ==========================================
        // Contact Information
        // ==========================================

        [MaxLength(20)]
        public string? MobileNumber { get; set; }

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        [EmailAddress]
        [MaxLength(250)]
        public string? Email { get; set; }


        // ==========================================
        // Corporate Information
        // ==========================================

        [MaxLength(250)]
        public string? CompanyName { get; set; }

        [MaxLength(20)]
        public string? CompanyNationalId { get; set; }

        [MaxLength(30)]
        public string? EconomicCode { get; set; }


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
        public string? HolooCustomerCode { get; set; }


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
        public string? InternalNotes { get; set; }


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
