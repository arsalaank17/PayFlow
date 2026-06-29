namespace PayFlow.Api.Services;

/// <summary>
/// Stores the result of an operation under a client-supplied idempotency key,
/// so a repeated request can return the original result instead of re-running.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>Returns the stored response for a key, or null if unseen.</summary>
    Task<string?> GetAsync(string key);

    /// <summary>Persists the response for a key.</summary>
    Task SaveAsync(string key, string response);
}
