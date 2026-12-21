using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    //۳. بخش محتوا و بازاریابی (UI Elements & Content)
    public class Slider : BaseEntity
    {
        public string ImageUrl { get; set; }
        public string LinkUrl { get; set; }
        public int SortOrder { get; set; }
        public new bool IsActive { get; set; }
    }

    public class Banner : BaseEntity
    {
        public string ImageUrl { get; set; }
        public string LinkUrl { get; set; }
        public string Position { get; set; } // مشخص می‌کند بنر در کجای صفحه نمایش داده شود
        public new bool IsActive { get; set; }
    }

    public class BlogPost : BaseEntity
    {
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string Content { get; set; }
        public string ImageUrl { get; set; }
        public DateTime PublishDate { get; set; }
        public int ViewCount { get; set; }
    }
}
