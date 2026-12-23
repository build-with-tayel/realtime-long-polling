using Microsoft.AspNetCore.Http.HttpResults;
using OrderTracker.Interfaces.Orders;
using OrderTracker.Models.Orders;

namespace OrderTracker.Endpoints.Orders;

public static class CreateOrderEndpoint
{
    public static IEndpointRouteBuilder MapCreateOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/orders", CreateOrder)
            .WithName("CreateOrder")
            .WithSummary("Create an order")
            .WithDescription("Creates an order in the Placed state.")
            .WithTags("Orders")
            .Produces<Order>(StatusCodes.Status201Created);

        return endpoints;
    }

    private static Created<Order> CreateOrder(IOrderStore store)
    {
        Order order = store.Create();
        return TypedResults.Created($"/orders/{order.Id}", order);
    }
}
