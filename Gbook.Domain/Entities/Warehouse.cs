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
    public class Warehouse : BaseEntity
    {
        // ==========================================
        // Basic Information
        // ==========================================

        [Required(ErrorMessage = "کد انبار الزامی است")]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;


        [Required(ErrorMessage = "نام انبار الزامی است")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;


        [MaxLength(2000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        public WarehouseType WarehouseType { get; set; }
            = WarehouseType.Central;


        // ==========================================
        // Contact Information
        // ==========================================

        [MaxLength(200)]
#nullable enable annotations
        public string? ManagerName { get; set; }
#nullable restore annotations


        [MaxLength(20)]
#nullable enable annotations
        public string? PhoneNumber { get; set; }
#nullable restore annotations


        [MaxLength(20)]
#nullable enable annotations
        public string? MobileNumber { get; set; }
#nullable restore annotations


        [MaxLength(250)]
        [EmailAddress]
#nullable enable annotations
        public string? Email { get; set; }
#nullable restore annotations


        // ==========================================
        // Location Information
        // ==========================================

        [MaxLength(100)]
        public string Country { get; set; } = "ایران";


        [MaxLength(100)]
#nullable enable annotations
        public string? Province { get; set; }
#nullable restore annotations


        [MaxLength(100)]
#nullable enable annotations
        public string? City { get; set; }
#nullable restore annotations


        [MaxLength(1000)]
#nullable enable annotations
        public string? Address { get; set; }
#nullable restore annotations


        [MaxLength(20)]
#nullable enable annotations
        public string? PostalCode { get; set; }
#nullable restore annotations


        [Column(TypeName = "decimal(9,6)")]
        [Range(-90.0, 90.0)]
        public decimal? Latitude { get; set; }


        [Column(TypeName = "decimal(9,6)")]
        [Range(-180.0, 180.0)]
        public decimal? Longitude { get; set; }


        // ==========================================
        // Capacity Management
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Capacity { get; set; }


        public WarehouseCapacityUnit CapacityUnit { get; set; }
            = WarehouseCapacityUnit.Piece;


        // ==========================================
        // Operational Configuration
        // ==========================================

        public WarehouseOperationalStatus OperationalStatus
        { get; set; }
            = WarehouseOperationalStatus.Operational;


        // انبار اصلی فروشگاه
        public bool IsDefault { get; set; } = false;


        // ==========================================
        // Sales Configuration
        // ==========================================

        // امکان تأمین سفارش اینترنتی
        public bool AllowOnlineSales { get; set; } = true;


        // امکان فروش حضوری
        public bool AllowInStoreSales { get; set; } = true;


        // ==========================================
        // Inventory Permissions
        // ==========================================

        // امکان ورود کالا
        public bool AllowStockIn { get; set; } = true;


        // امکان خروج کالا
        public bool AllowStockOut { get; set; } = true;


        // امکان رزرو کالا
        public bool AllowReservation { get; set; } = true;


        // امکان انتقال کالا از این انبار
        public bool AllowTransferOut { get; set; } = true;


        // امکان دریافت کالا از سایر انبارها
        public bool AllowTransferIn { get; set; } = true;


        // امکان دریافت کالای مرجوعی
        public bool AllowReturns { get; set; } = true;


        // امکان اصلاح موجودی
        public bool AllowStockAdjustment { get; set; } = true;


        // ==========================================
        // Fulfillment Configuration
        // ==========================================

        // عدد کمتر به معنای اولویت بیشتر است
        [Range(1, int.MaxValue)]
        public int FulfillmentPriority { get; set; } = 100;


        // ==========================================
        // Display Configuration
        // ==========================================

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        public DateTime? OpeningDate { get; set; }


        public DateTime? ClosingDate { get; set; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsOperational =>
            IsActive &&
            !IsDeleted &&
            OperationalStatus ==
                WarehouseOperationalStatus.Operational;


        [NotMapped]
        public bool CanFulfillOnlineOrders =>
            IsOperational &&
            AllowOnlineSales &&
            AllowStockOut &&
            AllowReservation;


        [NotMapped]
        public bool CanFulfillInStoreSales =>
            IsOperational &&
            AllowInStoreSales &&
            AllowStockOut;

        // ==========================================
        // Inventory Relations
        // ==========================================

        public ICollection<WarehouseInventory> WarehouseInventories
        { get; set; } = new List<WarehouseInventory>();
    }
}
