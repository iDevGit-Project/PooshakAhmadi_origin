using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record OrderRecipientRequest
    {
        // ==========================================
        // Recipient Full Name
        // ==========================================

        [Required(
            ErrorMessage = "نام گیرنده الزامی است.")]

        [StringLength(
            200,
            MinimumLength = 3,
            ErrorMessage = "نام گیرنده باید بین ۳ تا ۲۰۰ کاراکتر باشد.")]

        public string FullName { get; init; }
            = string.Empty;


        // ==========================================
        // Recipient Mobile Number
        // ==========================================

        [Required(
            ErrorMessage = "شماره همراه گیرنده الزامی است.")]

        [StringLength(
            20,
            ErrorMessage = "شماره همراه معتبر نیست.")]

        public string MobileNumber { get; init; }
            = string.Empty;
    }
}
