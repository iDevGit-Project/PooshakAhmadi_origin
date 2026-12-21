#nullable enable annotations
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record OrderShippingAddressRequest
    {
        // ==========================================
        // Existing Customer Address
        // ==========================================

        public int? CustomerAddressId { get; init; }


        // ==========================================
        // Country
        // ==========================================

        [Required(
            ErrorMessage = "کشور الزامی است.")]

        [MaxLength(100)]

        public string Country { get; init; }
            = "ایران";


        // ==========================================
        // Province
        // ==========================================

        [Required(
            ErrorMessage = "استان الزامی است.")]

        [MaxLength(100)]

        public string Province { get; init; }
            = string.Empty;


        // ==========================================
        // City
        // ==========================================

        [Required(
            ErrorMessage = "شهر الزامی است.")]

        [MaxLength(100)]

        public string City { get; init; }
            = string.Empty;


        // ==========================================
        // Full Address
        // ==========================================

        [Required(
            ErrorMessage = "آدرس کامل الزامی است.")]

        [MaxLength(1000)]

        public string AddressLine { get; init; }
            = string.Empty;


        // ==========================================
        // Postal Code
        // ==========================================

        [MaxLength(10)]

        public string? PostalCode { get; init; }
    }
}
