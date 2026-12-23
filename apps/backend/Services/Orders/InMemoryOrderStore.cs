using System.Collections.Concurrent;
using System.Globalization;
using OrderTracker.Interfaces.Orders;
using OrderTracker.Models.Orders;

namespace OrderTracker.Services.Orders;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<string, Order> _orders = new();
    private readonly OrderChangeWaiter _changeWaiter;
    private long _nextId;

    public InMemoryOrderStore(OrderChangeWaiter changeWaiter)
    {
        _changeWaiter = changeWaiter;
    }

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

        _changeWaiter.Publish(order);
        return order;
    }

    public bool TryGet(string id, out Order? order) =>
        _orders.TryGetValue(id, out order);

    public bool TryAdvance(string id, out Order? order)
    {
        while (_orders.TryGetValue(id, out Order? current))
        {
            if (current.Status is OrderStatus.Delivered)
            {
                order = current;
                return true;
            }

            var updated = current with
            {
                Status = current.Status + 1,
                UpdatedAt = DateTimeOffset.UtcNow,
                Version = current.Version + 1
            };

            if (_orders.TryUpdate(id, updated, current))
            {
                _changeWaiter.Publish(updated);
                order = updated;
                return true;
            }
        }

        order = null;
        return false;
    }
}
