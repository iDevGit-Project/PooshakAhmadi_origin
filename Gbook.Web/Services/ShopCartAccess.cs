using System.Security.Claims;
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Domain.Entities;

namespace Gbook.Web.Services;

public sealed class ShopCartAccess(ApplicationDbContext db)
{
    internal const string GuestCookie = "PooshakAhmadi.Cart";

    public Task<Customer?> CustomerAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return Task.FromResult<Customer?>(null);

        return db.Customers.AsNoTracking().SingleOrDefaultAsync(c =>
            c.UserId == id && c.IsActive && c.User != null && c.User.IsActive, ct);
    }

    public static string? ReadGuest(HttpContext http)
    {
        var value = http.Request.Cookies[GuestCookie];
        return value is { Length: 64 } && value.All(Uri.IsHexDigit) ? value : null;
    }

    public async Task<CartAccessContext> ResolveAsync(HttpContext http, CancellationToken ct)
    {
        var customer = await CustomerAsync(http.User, ct);
        return customer != null ? CartAccessContext.ForCustomer(customer.Id) : CartAccessContext.ForGuest(ReadGuest(http));
    }

    public static CookieOptions GuestOptions() =>
        new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = TimeSpan.FromDays(7) };
}
