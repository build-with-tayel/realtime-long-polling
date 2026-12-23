using Microsoft.AspNetCore.Http.HttpResults;
using OrderTracker.Interfaces.Orders;
using OrderTracker.Models.Orders;
using OrderTracker.Services.Orders;

namespace OrderTracker.Endpoints.Orders;

public static class WaitForOrderEndpoint
{
    public static IEndpointRouteBuilder MapWaitForOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/orders/{id}/wait", WaitForOrderAsync)
            .WithName("WaitForOrder")
            .WithSummary("Wait for an order update")
            .WithDescription("Returns immediately when the order is newer than afterVersion; otherwise holds the request until the order advances.")
            .WithTags("Orders", "Long polling")
            .Produces<Order>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Results<Ok<Order>, ProblemHttpResult>> WaitForOrderAsync(
        string id,
        long afterVersion,
        IOrderStore store,
        OrderChangeWaiter changeWaiter)
    {
        if (!store.TryGet(id, out Order? order) || order is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Order not found",
                detail: $"No order with ID '{id}' exists.");
        }

        Order changedOrder = await changeWaiter.WaitForChangeAsync(id, afterVersion);
        return TypedResults.Ok(changedOrder);
    }
}
