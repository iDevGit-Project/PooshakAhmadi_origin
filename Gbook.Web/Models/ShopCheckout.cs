using System.ComponentModel.DataAnnotations;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart.DTOs;

namespace Gbook.Web.Models;

#nullable enable annotations
public sealed record ShopCartView(CartSummaryResult? Cart, bool CanMerge);
#nullable restore annotations
public sealed record ShopCheckoutTicket(CartAccessContext Owner, Guid OperationId, byte[] Version, SaleLineQuote[] Lines,
#nullable enable annotations
    string? DestinationKey, ShippingQuote[]? ShippingQuotes);
#nullable restore annotations
public sealed record ShopPaymentTicket(CartAccessContext Owner, Guid CheckoutId, string OrderNumber, decimal Total);
public sealed record ShopPaymentView(string OrderNumber, decimal Total, string Ticket, string Message);

public sealed class ShopCheckoutInput
{
#nullable enable annotations
    public string? Ticket { get; set; }
#nullable restore annotations
    public bool Confirmed { get; set; }
    public OrderRecipientRequest Recipient { get; set; } = new();
    [Required(ErrorMessage = "شهر مقصد را انتخاب کنید.")]
    [MaxLength(7)]
#nullable enable annotations
    public string? DestinationKey { get; set; }
#nullable restore annotations
    public int? ShippingMethodId { get; set; }
    [Required(ErrorMessage = "نشانی کامل الزامی است.")]
    [MaxLength(1000)]
    public string AddressLine { get; set; } = "";
    [MaxLength(10)]
#nullable enable annotations
    public string? PostalCode { get; set; }
#nullable restore annotations
}
public sealed record ShopShippingLocation(string Key, string Name);
public sealed record ShopShippingProvince(string Name, IReadOnlyList<ShopShippingLocation> Cities);
public sealed record ShopCheckoutView(CheckoutPreviewResult Preview, ShopCheckoutInput Input,
#nullable enable annotations
    IReadOnlyList<ShopShippingProvince> ShippingProvinces, IReadOnlyList<ShippingQuote>? ShippingQuotes);
#nullable restore annotations
