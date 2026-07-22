using System.Collections.Concurrent;

namespace HarborClaims.Api.Claims;

// The claims of record. In-memory for the walking skeleton; a real store lands
// in a later spec. Thread-safe so concurrent intake never loses a claim.
public sealed class ClaimsStore
{
    private readonly ConcurrentDictionary<Guid, Claim> _claims = new();

    // Policy key -> the claims already on that policy, so intake can pull candidates
    // without scanning every claim on file.
    private readonly Dictionary<string, List<Guid>> _byPolicy = new(StringComparer.Ordinal);

    // Match-then-write spans a read AND a write, so a concurrent dictionary cannot hold
    // the invariant on its own: two simultaneous reports of one loss would both see "no
    // match" and both open a claim — precisely the outcome 0016 exists to prevent. One
    // gate covers the whole decide-and-persist. Per-policy striping is a concern for the
    // real store, not for an in-memory skeleton.
    private readonly Lock _intakeGate = new();

    public Claim? Get(Guid id) => _claims.TryGetValue(id, out var claim) ? claim : null;

    // Runs `decide` against this report's candidate claims and persists its verdict, all
    // under one gate. The decision itself stays in ClaimsService — the store only
    // guarantees that nothing else intakes a report on this policy in between.
    public IntakeOutcome Intake(string? policyNumber, Func<IReadOnlyList<Claim>, IntakeOutcome> decide)
    {
        lock (_intakeGate)
        {
            var outcome = decide(CandidatesFor(policyNumber));

            if (outcome.Claim is { } claim)
            {
                Persist(claim);
            }

            return outcome;
        }
    }

    private IReadOnlyList<Claim> CandidatesFor(string? policyNumber)
    {
        // A report with no policy number gets NO bucket, deliberately. Coalescing a
        // missing number to "" here would bucket every no-policy report together and
        // merge unrelated reporters' losses into one claim.
        if (!DuplicateMatcher.IsEligible(policyNumber))
        {
            return [];
        }

        return _byPolicy.TryGetValue(DuplicateMatcher.KeyFor(policyNumber), out var ids)
            ? [.. ids.Select(id => _claims[id])]
            : [];
    }

    // A merge rewrites the claim of record under its existing id — there is no remove
    // path here, so no source report is ever dropped.
    private void Persist(Claim claim)
    {
        var isNewClaim = !_claims.ContainsKey(claim.Id);
        _claims[claim.Id] = claim;

        if (!isNewClaim)
        {
            return;
        }

        var key = DuplicateMatcher.KeyFor(claim.PolicyNumber);
        if (!_byPolicy.TryGetValue(key, out var ids))
        {
            _byPolicy[key] = ids = [];
        }

        ids.Add(claim.Id);
    }
}
