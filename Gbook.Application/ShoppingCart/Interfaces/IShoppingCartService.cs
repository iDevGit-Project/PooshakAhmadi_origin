#nullable enable annotations
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.Interfaces
{
    public interface IShoppingCartService
    {
        // ==========================================
        // Get Or Create Shopping Cart
        // ==========================================

        Task<CartSessionResult> GetOrCreateCartAsync(
            CartAccessContext access,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Get Existing Shopping Cart
        // ==========================================

        Task<CartSummaryResult?> GetCartAsync(
            CartAccessContext access,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Add Product Variant
        // ==========================================

        Task<CartSessionResult> AddItemAsync(
            CartAccessContext access,
            AddCartItemRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Update Item Quantity
        // ==========================================

        Task<CartSummaryResult> UpdateItemQuantityAsync(
            CartAccessContext access,
            UpdateCartItemQuantityRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Remove Cart Item
        // ==========================================

        Task<CartSummaryResult> RemoveItemAsync(
            CartAccessContext access,
            RemoveCartItemRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Change Sales Channel
        // ==========================================

        Task<CartSummaryResult> ChangeSalesChannelAsync(
            CartAccessContext access,
            ChangeCartSalesChannelRequest request,
            CancellationToken cancellationToken = default);


        Task<CartSummaryResult> ConvertWholesaleToRetailAsync(
            CartAccessContext access, int cartItemId, byte[] expectedRowVersion,
            decimal confirmedRetailPrice, CancellationToken cancellationToken = default);

        // ==========================================
        // Merge Guest Cart Into Customer Cart
        // ==========================================

        Task<CartSummaryResult> MergeGuestCartAsync(
            int authenticatedCustomerId,
            string guestToken,
            CancellationToken cancellationToken = default);
    }
}
