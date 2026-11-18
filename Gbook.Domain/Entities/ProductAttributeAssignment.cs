using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class ProductAttributeAssignment : BaseEntity
    {
        // ==========================================
        // Product Relation
        // ==========================================

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;


        // ==========================================
        // Product Attribute Relation
        // ==========================================

        public int ProductAttributeId { get; set; }

        public ProductAttribute ProductAttribute
        { get; set; } = null!;


        // ==========================================
        // Attribute Value Relation
        // ==========================================

        public int ProductAttributeValueId { get; set; }

        public ProductAttributeValue ProductAttributeValue
        { get; set; } = null!;


        // ==========================================
        // Display Configuration
        // ==========================================

        [Range(0, int.MaxValue)]
        public int DisplayOrder { get; set; } = 0;
    }
}
