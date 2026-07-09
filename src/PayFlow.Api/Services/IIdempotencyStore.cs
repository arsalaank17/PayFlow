namespace PayFlow.Api.Services;

/// <summary>
/// Stores an operation's result under a client-supplied idempotency key so a
/// repeated request returns the original result instead of re-running.
/// </summary>
public interface IIdempotencyStore
{
    Task<string?> GetAsync(string key);
    Task SaveAsync(string key, string response);
}
