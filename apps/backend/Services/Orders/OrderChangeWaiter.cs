using System.Collections.Concurrent;
using OrderTracker.Models.Orders;

namespace OrderTracker.Services.Orders;

public sealed class OrderChangeWaiter
{
    private readonly ConcurrentDictionary<string, OrderState> _states = new();

    public Task<Order> WaitForChangeAsync(string orderId, long knownVersion)
    {
        OrderState state = _states.GetOrAdd(orderId, static _ => new OrderState());

        lock (state.Gate)
        {
            if (state.Latest is { } latest && latest.Version > knownVersion)
            {
                return Task.FromResult(latest);
            }

            var completion = new TaskCompletionSource<Order>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            state.Waiters.Add(new WaitRegistration(knownVersion, completion));
            return completion.Task;
        }
    }

    public void Publish(Order order)
    {
        OrderState state = _states.GetOrAdd(order.Id, static _ => new OrderState());
        List<WaitRegistration>? released = null;

        lock (state.Gate)
        {
            if (state.Latest is { } latest && latest.Version >= order.Version)
            {
                return;
            }

            state.Latest = order;

            for (int index = state.Waiters.Count - 1; index >= 0; index--)
            {
                WaitRegistration registration = state.Waiters[index];
                if (order.Version <= registration.KnownVersion)
                {
                    continue;
                }

                released ??= [];
                released.Add(registration);
                state.Waiters.RemoveAt(index);
            }
        }

        if (released is null)
        {
            return;
        }

        foreach (WaitRegistration registration in released)
        {
            registration.Completion.TrySetResult(order);
        }
    }

    private sealed class OrderState
    {
        public object Gate { get; } = new();

        public Order? Latest { get; set; }

        public List<WaitRegistration> Waiters { get; } = [];
    }

    private sealed record WaitRegistration(
        long KnownVersion,
        TaskCompletionSource<Order> Completion);
}
