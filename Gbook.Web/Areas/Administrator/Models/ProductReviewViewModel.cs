using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductReviewViewModel
    {
        public int ProductId { get; set; }

        [Display(Name = "عنوان محصول")]
        public string Title { get; set; }

        [Display(Name = "نقد و بررسی (توضیحات کامل)")]
        public string ReviewDescription { get; set; }
    }
}
