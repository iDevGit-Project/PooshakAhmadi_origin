using System.Security.Claims;

namespace Gbook.Web.Helpers
{
    // یک Extension Method می‌سازیم تا شناسه کاربر را مستقیماً از Claims (که از توکن JWT خوانده می‌شود) استخراج کند.
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal principal)
        {
            if (principal == null)
                throw new ArgumentNullException(nameof(principal));

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }

            throw new UnauthorizedAccessException("شناسه کاربر در توکن یافت نشد.");
        }
    }
}
