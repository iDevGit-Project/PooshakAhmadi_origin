namespace Gbook.Web.Models
{
    public class ErrorViewModel
    {
#nullable enable annotations
        public string? RequestId { get; set; }
#nullable restore annotations

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
