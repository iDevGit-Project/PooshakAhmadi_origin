using System.ComponentModel.DataAnnotations;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart.DTOs;

namespace Gbook.Web.Models;

public sealed record ShopCartView(CartSummaryResult? Cart, bool CanMerge);
public sealed record ShopCheckoutTicket(CartAccessContext Owner, Guid OperationId, byte[] Version, SaleLineQuote[] Lines,
    string? DestinationKey, ShippingQuote[]? ShippingQuotes);
public sealed class ShopCheckoutInput
{
    public string? Ticket { get; set; }
    public bool Confirmed { get; set; }
    public OrderRecipientRequest Recipient { get; set; } = new();
    [Required(ErrorMessage = "شهر مقصد را انتخاب کنید.")]
    [MaxLength(7)]
    public string? DestinationKey { get; set; }
    public int? ShippingMethodId { get; set; }
    [Required(ErrorMessage = "نشانی کامل الزامی است.")]
    [MaxLength(1000)]
    public string AddressLine { get; set; } = "";
    [MaxLength(10)]
    public string? PostalCode { get; set; }
}
public sealed record ShopShippingLocation(string Key, string Name);
public sealed record ShopShippingProvince(string Name, IReadOnlyList<ShopShippingLocation> Cities);
public sealed record ShopCheckoutView(CheckoutPreviewResult Preview, ShopCheckoutInput Input,
    IReadOnlyList<ShopShippingProvince> ShippingProvinces, IReadOnlyList<ShippingQuote>? ShippingQuotes);
