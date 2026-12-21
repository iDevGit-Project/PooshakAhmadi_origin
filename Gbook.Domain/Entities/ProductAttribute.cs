using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class ProductAttribute : BaseEntity
    {
        // ==========================================
        // Basic Information
        // ==========================================

        // عنوان فارسی ویژگی
        [Required(ErrorMessage = "عنوان ویژگی الزامی است")]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;


        // شناسه انگلیسی و یکتای ویژگی
        [Required(ErrorMessage = "کد ویژگی الزامی است")]
        [MaxLength(100)]
        public string Code { get; set; } = string.Empty;


        // توضیحات ویژگی
        [MaxLength(1000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Attribute Configuration
        // ==========================================

        // آیا این ویژگی در ایجاد تنوع کالا نقش دارد؟
        public bool IsVariantAttribute { get; set; } = false;


        // آیا در فیلتر محصولات نمایش داده شود؟
        public bool IsFilterable { get; set; } = true;


        // آیا در مشخصات محصول نمایش داده شود؟
        public bool IsVisibleOnProductPage { get; set; } = true;


        // آیا به صورت نمونه رنگ نمایش داده شود؟
        public bool IsColorSwatch { get; set; } = false;


        // امکان انتخاب چند مقدار برای یک ویژگی
        public bool AllowMultipleValues { get; set; } = false;

        // ==========================================
        // Display Settings
        // ==========================================

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Navigation Properties
        // ==========================================

        public ICollection<ProductAttributeValue> AttributeValues
        { get; set; } = new List<ProductAttributeValue>();

        // ==========================================
        // Product Attribute Assignments
        // ==========================================

        public ICollection<ProductAttributeAssignment>
            ProductAttributeAssignments
        { get; set; }
            = new List<ProductAttributeAssignment>();
    }
}
