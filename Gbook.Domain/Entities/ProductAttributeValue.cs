using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class ProductAttributeValue : BaseEntity
    {
        // ==========================================
        // Attribute Relation
        // ==========================================

        public int ProductAttributeId { get; set; }

        public ProductAttribute ProductAttribute { get; set; } = null!;


        // ==========================================
        // Basic Information
        // ==========================================

        // عنوان قابل نمایش
        [Required(ErrorMessage = "عنوان مقدار ویژگی الزامی است")]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;


        // کد مقدار ویژگی
        [Required(ErrorMessage = "کد مقدار ویژگی الزامی است")]
        [MaxLength(100)]
        public string Code { get; set; } = string.Empty;


        // توضیحات
        [MaxLength(1000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Visual Configuration
        // ==========================================

        // کد رنگ HEX
        [MaxLength(7)]
        [RegularExpression(
            @"^#[0-9A-Fa-f]{6}$",
            ErrorMessage = "کد رنگ وارد شده معتبر نیست")]
#nullable enable annotations
        public string? HexColor { get; set; }
#nullable restore annotations


        // تصویر نمونه ویژگی
        [MaxLength(500)]
#nullable enable annotations
        public string? ImageUrl { get; set; }
#nullable restore annotations


        // ==========================================
        // Display Settings
        // ==========================================

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Navigation Properties
        // ==========================================

        public ICollection<VariantAttributeValue> VariantAttributeValues
        { get; set; } = new List<VariantAttributeValue>();

        // ==========================================
        // Product Attribute Assignments
        // ==========================================

        public ICollection<ProductAttributeAssignment>
            ProductAttributeAssignments
        { get; set; }
            = new List<ProductAttributeAssignment>();
    }
}
