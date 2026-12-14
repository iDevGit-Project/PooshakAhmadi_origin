using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Domain.Entities;

public static class OrderStatusTransitions
{
    public static OrderStatus? Next(OrderStatus current) => current switch
    {
        OrderStatus.Paid => OrderStatus.Processing,
        OrderStatus.Processing => OrderStatus.ReadyToShip,
        OrderStatus.ReadyToShip => OrderStatus.Shipped,
        OrderStatus.Shipped => OrderStatus.Delivered,
        _ => null
    };
}
