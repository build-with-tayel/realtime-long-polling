using System.Collections.Concurrent;
using OrderTracker.Models.Orders;

namespace OrderTracker.Services.Orders;

public sealed class OrderChangeWaiter
{
    private readonly ConcurrentDictionary<string, OrderState> _states = new();

    public Task<Order> WaitForChangeAsync(
        string orderId,
        long knownVersion,
        CancellationToken cancellationToken)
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
            var registration = new WaitRegistration(knownVersion, completion);

            state.Waiters.Add(registration);
            registration.CancellationRegistration = cancellationToken.Register(
                static callbackState =>
                {
                    var context = (CancellationContext)callbackState!;
                    context.Owner.CancelWait(context.State, context.Registration, context.Token);
                },
                new CancellationContext(this, state, registration, cancellationToken));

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
            registration.CancellationRegistration.Dispose();
            registration.Completion.TrySetResult(order);
        }
    }

    internal int GetActiveWaitCount(string orderId)
    {
        if (!_states.TryGetValue(orderId, out OrderState? state))
        {
            return 0;
        }

        lock (state.Gate)
        {
            return state.Waiters.Count;
        }
    }

    private void CancelWait(
        OrderState state,
        WaitRegistration registration,
        CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            if (!state.Waiters.Remove(registration))
            {
                return;
            }
        }

        registration.Completion.TrySetCanceled(cancellationToken);
    }

    private sealed class OrderState
    {
        public object Gate { get; } = new();

        public Order? Latest { get; set; }

        public List<WaitRegistration> Waiters { get; } = [];
    }

    private sealed class WaitRegistration(
        long knownVersion,
        TaskCompletionSource<Order> completion)
    {
        public long KnownVersion { get; } = knownVersion;

        public TaskCompletionSource<Order> Completion { get; } = completion;

        public CancellationTokenRegistration CancellationRegistration { get; set; }
    }

    private sealed record CancellationContext(
        OrderChangeWaiter Owner,
        OrderState State,
        WaitRegistration Registration,
        CancellationToken Token);
}
