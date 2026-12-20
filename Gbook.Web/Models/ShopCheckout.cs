using System.ComponentModel.DataAnnotations;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart.DTOs;

namespace Gbook.Web.Models;

public sealed record ShopCartView(CartSummaryResult? Cart, bool CanMerge);
public sealed record ShopCheckoutTicket(CartAccessContext Owner, Guid OperationId, byte[] Version, SaleLineQuote[] Lines);
public sealed class ShopCheckoutInput
{
    [Required] public string Ticket { get; set; } = "";
    public bool Confirmed { get; set; }
    public OrderRecipientRequest Recipient { get; set; } = new();
    public OrderShippingAddressRequest ShippingAddress { get; set; } = new();
}
public sealed record ShopCheckoutView(CheckoutPreviewResult Preview, ShopCheckoutInput Input);
