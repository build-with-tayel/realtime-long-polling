using OrderTracker.Interfaces.Orders;
using OrderTracker.Services.Orders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();

var app = builder.Build();

app.MapGet("/health", () => TypedResults.Ok(new { status = "Healthy" }))
    .WithName("GetHealth")
    .WithSummary("Check API health")
    .WithDescription("Returns a small response when the API is ready to accept requests.")
    .WithTags("Health")
    .Produces(StatusCodes.Status200OK);

app.Run();

public partial class Program;
