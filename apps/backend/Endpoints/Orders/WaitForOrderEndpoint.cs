using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using OrderTracker.Interfaces.Orders;
using OrderTracker.Models.Orders;
using OrderTracker.Options;
using OrderTracker.Services.Orders;

namespace OrderTracker.Endpoints.Orders;

public static class WaitForOrderEndpoint
{
    public static IEndpointRouteBuilder MapWaitForOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/orders/{id}/wait", WaitForOrderAsync)
            .WithName("WaitForOrder")
            .WithSummary("Wait for an order update")
            .WithDescription("Returns immediately when the order is newer than afterVersion. Otherwise, it holds the request until the order advances or returns an empty 204 after 25 seconds; reconnect immediately after a 204.")
            .WithTags("Orders", "Long polling")
            .Produces<Order>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Results<Ok<Order>, NoContent, ProblemHttpResult>> WaitForOrderAsync(
        string id,
        long afterVersion,
        HttpContext context,
        IOrderStore store,
        OrderChangeWaiter changeWaiter,
        LongPollingMetrics metrics,
        IOptions<LongPollingOptions> options)
    {
        if (!store.TryGet(id, out Order? order) || order is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Order not found",
                detail: $"No order with ID '{id}' exists.");
        }

        using var timeout = new CancellationTokenSource(options.Value.Timeout);
        using var waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token,
            context.RequestAborted);
        var outcome = LongPollingOutcome.Failed;
        metrics.WaitStarted();

        try
        {
            Order changedOrder = await changeWaiter.WaitForChangeAsync(
                id,
                afterVersion,
                waitCancellation.Token);

            outcome = LongPollingOutcome.Updated;
            return TypedResults.Ok(changedOrder);
        }
        catch (OperationCanceledException) when (
            timeout.IsCancellationRequested && !context.RequestAborted.IsCancellationRequested)
        {
            outcome = LongPollingOutcome.TimedOut;
            return TypedResults.NoContent();
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            outcome = LongPollingOutcome.Cancelled;
            throw;
        }
        finally
        {
            metrics.WaitEnded(outcome);
        }
    }
}
