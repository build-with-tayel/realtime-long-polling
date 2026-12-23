using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OrderTracker.Options;

namespace OrderTracker.Api.Tests;

public sealed class LongPollingEndpointTests
{
    [Fact]
    public async Task WaitForOrder_ReturnsNoContentAfterTimeout()
    {
        await using WebApplicationFactory<Program> factory =
            new WebApplicationFactory<Program>().WithWebHostBuilder(ConfigureShortTimeout);
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage createResponse = await client.PostAsync("/orders", content: null);
        await using Stream createBody = await createResponse.Content.ReadAsStreamAsync();
        using JsonDocument order = await JsonDocument.ParseAsync(createBody);
        string? orderId = order.RootElement.GetProperty("id").GetString();
        long version = order.RootElement.GetProperty("version").GetInt64();

        Assert.NotNull(orderId);

        using HttpResponseMessage response = await client.GetAsync(
            $"/orders/{orderId}/wait?afterVersion={version}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    private static void ConfigureShortTimeout(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
            services.Configure<LongPollingOptions>(options =>
                options.Timeout = TimeSpan.FromMilliseconds(50)));
    }
}
