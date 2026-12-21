using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class ProductVariant : BaseEntity
    {
        public decimal? WholesaleUnitPrice { get; set; }

        // ==========================================
        // Product Relation
        // ==========================================

        public int ProductId { get; set; }


        public Product Product { get; set; } = null!;


        // ==========================================
        // Identification
        // ==========================================

        // شناسه یکتای قابل فروش کالا
        [Required(ErrorMessage = "شناسه SKU الزامی است")]
        [MaxLength(100)]
        public string SKU { get; set; } = string.Empty;


        // بارکد کالا
        [MaxLength(100)]
#nullable enable annotations
        public string? Barcode { get; set; }
#nullable restore annotations


        // ==========================================
        // Pricing
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountedPrice { get; set; }


        // ==========================================
        // Inventory
        // ==========================================

        // موجودی واقعی
        [Range(0, int.MaxValue)]
        public int Stock { get; set; } = 0;


        // موجودی رزروشده برای سفارش‌ها
        [Range(0, int.MaxValue)]
        public int ReservedStock { get; set; } = 0;


        // موجودی قابل فروش
        [NotMapped]
        public int AvailableStock => Stock - ReservedStock;


        // حد هشدار کاهش موجودی
        [Range(0, int.MaxValue)]
        public int LowStockThreshold { get; set; } = 5;


        // ==========================================
        // Calculated Properties
        // ==========================================

        // قیمت عمومی مؤثر؛ قیمت اختصاصی انبار در سرویس قیمت‌گذاری انتخاب می‌شود.
        [NotMapped]
        public decimal EffectivePrice => DiscountedPrice ?? Price;


        // وضعیت موجودی
        [NotMapped]
        public bool IsInStock => AvailableStock > 0;


        // وضعیت کاهش موجودی
        [NotMapped]
        public bool IsLowStock =>
            AvailableStock > 0 &&
            AvailableStock <= LowStockThreshold;


        // ==========================================
        // Display Configuration
        // ==========================================

        // تنوع پیش‌فرض برای نمایش
        public bool IsDefault { get; set; } = false;


        // ترتیب نمایش تنوع
        public int DisplayOrder { get; set; } = 0;

        // ==========================================
        // Dynamic Attribute Relations
        // ==========================================

        public ICollection<VariantAttributeValue> VariantAttributeValues
        { get; set; } = new List<VariantAttributeValue>();

        // ==========================================
        // Warehouse Inventory Relations
        // ==========================================

        public ICollection<WarehouseInventory> WarehouseInventories
        { get; set; } = new List<WarehouseInventory>();

        // ==========================================
        // Price History Relations
        // ==========================================

        public ICollection<ProductPriceHistory> ProductPriceHistories
        { get; set; } = new List<ProductPriceHistory>();
    }
} 
