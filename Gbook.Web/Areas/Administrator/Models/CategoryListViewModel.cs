namespace Gbook.Web.Areas.Administrator.Models
{
    public class CategoryListViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int Depth { get; set; }
        public bool HasChildren { get; set; }
        // Zero indicates a legacy orphan or a branch not reachable from a valid root.
        public int RootCategoryId { get; set; }
        public string RootCategoryName { get; set; } = string.Empty;
        public string ParentCategoryName { get; set; } = string.Empty;
    }
}
