namespace HarborClaims.Api.Claims;

// Decides whether a new FNOL is a re-report of a loss already on file.
//
// THE MATCH KEY IS THE POLICY NUMBER ALONE. The 7-day loss-date window is a predicate
// evaluated per candidate, never part of the key — a window is relative to each
// candidate's own LossDate, so it cannot be baked into a hash. Bucketing by calendar
// week or by DayNumber / 7 looks equivalent and is not: it splits May 7 and May 9 (two
// days apart) into different buckets while joining pairs six days apart only when they
// happen to land in the same one. Hash the exact-equality part; scan the range part.
public static class DuplicateMatcher
{
    // Inclusive — a report exactly 7 days from a claim's loss date IS a duplicate.
    public const int WindowDays = 7;

    // A report with no policy number has no key and is never compared to anything.
    public static bool IsEligible(string? policyNumber) => !string.IsNullOrWhiteSpace(policyNumber);

    // The bucket key. Never call this without IsEligible passing first — it throws rather
    // than coalescing, deliberately. Normalizing a missing policy number to "" would make
    // "" a real bucket, and every no-policy report from unrelated reporters would collide
    // there and merge two strangers' losses into one claim.
    public static string KeyFor(string? policyNumber) =>
        IsEligible(policyNumber)
            ? policyNumber!.Trim().ToUpperInvariant()
            : throw new ArgumentException(
                "A report with no policy number is never keyed — route it to manual review.",
                nameof(policyNumber));

    public static bool IsWithinWindow(DateOnly reportLossDate, DateOnly claimLossDate) =>
        Math.Abs(reportLossDate.DayNumber - claimLossDate.DayNumber) <= WindowDays;

    // Candidates are the claims already bucketed under this report's policy key. The
    // policy comparison is re-applied here on purpose: it is the one check that stops a
    // store-side indexing bug from merging two different policyholders' claims.
    public static MatchOutcome Match(FnolReport report, IReadOnlyList<Claim> candidates)
    {
        if (!IsEligible(report.PolicyNumber))
        {
            return MatchOutcome.NotEligible("missing-policy-number");
        }

        var key = KeyFor(report.PolicyNumber);
        var matches = candidates
            .Where(candidate =>
                KeyFor(candidate.PolicyNumber) == key
                && IsWithinWindow(report.LossDate, candidate.LossDate))
            .ToList();

        return matches.Count switch
        {
            0 => MatchOutcome.NoMatch(),
            1 => MatchOutcome.Matched(matches[0]),
            _ => MatchOutcome.Ambiguous("ambiguous-match"),
        };
    }
}
