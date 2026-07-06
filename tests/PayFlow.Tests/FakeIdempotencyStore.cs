using PayFlow.Api.Services;

namespace PayFlow.Tests;

/// <summary>
/// In-memory <see cref="IIdempotencyStore"/> for unit tests. Lets us exercise
/// the payment logic without a real DynamoDB — this is exactly why the payment
/// service depends on the interface rather than the concrete Dynamo store.
/// </summary>
public class FakeIdempotencyStore : IIdempotencyStore
{
    private readonly Dictionary<string, string> _store = new();

    public Task<string?> GetAsync(string key) =>
        Task.FromResult(_store.TryGetValue(key, out var value) ? value : null);

    public Task SaveAsync(string key, string response)
    {
        _store[key] = response;
        return Task.CompletedTask;
    }
}
