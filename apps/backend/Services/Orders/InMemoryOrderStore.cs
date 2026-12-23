using System.Collections.Concurrent;
using System.Globalization;
using OrderTracker.Interfaces.Orders;
using OrderTracker.Models.Orders;

namespace OrderTracker.Services.Orders;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<string, Order> _orders = new();
    private long _nextId;

    public Order Create()
    {
        long number = Interlocked.Increment(ref _nextId);
        var order = new Order(
            $"ORD-{number.ToString("D4", CultureInfo.InvariantCulture)}",
            OrderStatus.Placed,
            DateTimeOffset.UtcNow,
            0);

        if (!_orders.TryAdd(order.Id, order))
        {
            throw new InvalidOperationException($"Could not create order {order.Id}.");
        }

        return order;
    }

    public bool TryGet(string id, out Order? order) =>
        _orders.TryGetValue(id, out order);
}
