using System.Collections.Concurrent;

namespace HarborClaims.Api.Claims;

// The claims of record. In-memory for the walking skeleton; a real store lands
// in a later spec. Thread-safe so concurrent intake never loses a claim.
public sealed class ClaimsStore
{
    private readonly ConcurrentDictionary<Guid, Claim> _claims = new();

    public Claim Add(Claim claim)
    {
        _claims[claim.Id] = claim;
        return claim;
    }

    public Claim? Get(Guid id) => _claims.TryGetValue(id, out var claim) ? claim : null;

    public IReadOnlyCollection<Claim> All => _claims.Values.ToArray();
}
