using OrderTracker.Models.Orders;
using OrderTracker.Services.Orders;

namespace OrderTracker.Api.Tests;

public sealed class OrderChangeWaiterTests
{
    [Fact]
    public async Task WaitForChangeAsync_CompletesAfterOrderAdvances()
    {
        var waiter = new OrderChangeWaiter();
        var store = new InMemoryOrderStore(waiter);
        Order created = store.Create();

        Task<Order> pendingWait = waiter.WaitForChangeAsync(
            created.Id,
            created.Version,
            CancellationToken.None);

        bool advanced = store.TryAdvance(created.Id, out Order? updated);
        Order result = await pendingWait;

        Assert.True(advanced);
        Assert.NotNull(updated);
        Assert.Equal(OrderStatus.Preparing, result.Status);
        Assert.Equal(created.Version + 1, result.Version);
        Assert.Equal(updated, result);
    }

    [Fact]
    public async Task WaitForChangeAsync_RemovesWaitWhenCancelled()
    {
        var waiter = new OrderChangeWaiter();
        var store = new InMemoryOrderStore(waiter);
        Order created = store.Create();
        using var cancellation = new CancellationTokenSource();

        Task<Order> pendingWait = waiter.WaitForChangeAsync(
            created.Id,
            created.Version,
            cancellation.Token);
        Assert.Equal(1, waiter.GetActiveWaitCount(created.Id));

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pendingWait);
        Assert.Equal(0, waiter.GetActiveWaitCount(created.Id));
    }
}
