using PooshakAhmadi.Application.ShoppingCart.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.Interfaces
{
    public interface ICartCheckoutPreviewService
    {
        Task<CheckoutPreviewResult> PrepareAsync(CartAccessContext access, CancellationToken cancellationToken = default);
    }
}
