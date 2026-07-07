using System.Net;
using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayFlow.Api.Data;
using PayFlow.Api.Dtos;
using Testcontainers.MySql;

namespace PayFlow.Tests;

/// <summary>
/// Starts a real MySQL and a real DynamoDB Local (via Testcontainers) once, and
/// boots the actual API against them with WebApplicationFactory. Shared across
/// the tests in the class so the containers start only once.
/// </summary>
public class ApiFixture : IAsyncLifetime
{
    private readonly MySqlContainer _mysql = new MySqlBuilder()
        .WithDatabase("payflow")
        .WithUsername("root")
        .WithPassword("root")
        .Build();

    private readonly IContainer _dynamo = new ContainerBuilder()
        .WithImage("amazon/dynamodb-local")
        .WithPortBinding(8000, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(8000))
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _mysql.StartAsync();
        await _dynamo.StartAsync();

        var dynamoUrl = $"http://localhost:{_dynamo.GetMappedPublicPort(8000)}";

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:MySql", _mysql.GetConnectionString());
            builder.UseSetting("Dynamo:ServiceUrl", dynamoUrl);
        });

        // Force the host to build/start (applies migrations, creates the Dynamo table).
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        Factory.Dispose();
        await _mysql.DisposeAsync();
        await _dynamo.DisposeAsync();
    }
}

public class ApiIntegrationTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _fixture;

    public ApiIntegrationTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Create_then_get_roundtrips()
    {
        var client = _fixture.Factory.CreateClient();

        var create = await client.PostAsJsonAsync("/orders",
            new CreateOrderRequest("cust-itest", 25m));
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<OrderResponse>();

        var get = await client.GetAsync($"/orders/{created!.Id}");
        get.EnsureSuccessStatusCode();
        var fetched = await get.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal("cust-itest", fetched.CustomerId);
        Assert.Equal(25m, fetched.Amount);
        Assert.Equal("Pending", fetched.Status);
    }

    [Fact]
    public async Task Paying_twice_with_same_key_charges_once()
    {
        var client = _fixture.Factory.CreateClient();

        // Create an order to pay for.
        var create = await client.PostAsJsonAsync("/orders",
            new CreateOrderRequest("cust-pay", 40m));
        var order = await create.Content.ReadFromJsonAsync<OrderResponse>();

        // Pay twice with the same idempotency key.
        var first = await PayAsync(client, order!.Id, "itest-key-1");
        var second = await PayAsync(client, order.Id, "itest-key-1");

        first.EnsureSuccessStatusCode();
        second.EnsureSuccessStatusCode();

        var firstResult = await first.Content.ReadFromJsonAsync<PaymentResult>();
        var secondResult = await second.Content.ReadFromJsonAsync<PaymentResult>();

        // Same payment returned both times — no double charge.
        Assert.Equal(firstResult!.PaymentId, secondResult!.PaymentId);

        // And the order is now Paid.
        var get = await client.GetAsync($"/orders/{order.Id}");
        var fetched = await get.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Paid", fetched!.Status);
    }

    [Fact]
    public async Task Paying_without_idempotency_key_is_rejected()
    {
        var client = _fixture.Factory.CreateClient();
        var create = await client.PostAsJsonAsync("/orders",
            new CreateOrderRequest("cust-nokey", 10m));
        var order = await create.Content.ReadFromJsonAsync<OrderResponse>();

        var resp = await client.PostAsync($"/orders/{order!.Id}/payments", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    private static Task<HttpResponseMessage> PayAsync(HttpClient client, Guid orderId, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/orders/{orderId}/payments");
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }
}
