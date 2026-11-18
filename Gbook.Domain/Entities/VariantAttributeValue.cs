using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class VariantAttributeValue : BaseEntity
    {
        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int ProductVariantId { get; set; }

        public ProductVariant ProductVariant { get; set; } = null!;


        // ==========================================
        // Product Attribute Relation
        // ==========================================

        public int ProductAttributeId { get; set; }

        public ProductAttribute ProductAttribute { get; set; } = null!;


        // ==========================================
        // Attribute Value Relation
        // ==========================================

        public int ProductAttributeValueId { get; set; }

        public ProductAttributeValue ProductAttributeValue
        { get; set; } = null!;
    }
}
