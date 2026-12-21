namespace PooshakAhmadi.Application.Orders.DTOs;

public sealed record ShippingDestination(string ProvinceCode, string CityCode);

public sealed record ShippingQuote(int MethodId, int RateId, string MethodName, decimal Amount)
{
    public bool FitsOrder(decimal itemsAmount) => itemsAmount + Amount <= 9999999999999999.99m;
}

public sealed record ShippingConfirmation(ShippingDestination Destination, ShippingQuote Quote);
