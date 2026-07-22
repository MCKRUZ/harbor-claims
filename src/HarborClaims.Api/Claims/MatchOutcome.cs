namespace HarborClaims.Api.Claims;

// The duplicate matcher's verdict. Claim is set only when Result is Matched;
// Reason is set only when the report needs a human (NotEligible / Ambiguous).
public sealed record MatchOutcome(MatchResult Result, Claim? Claim, string? Reason)
{
    public static MatchOutcome NotEligible(string reason) => new(MatchResult.NotEligible, null, reason);

    public static MatchOutcome NoMatch() => new(MatchResult.NoMatch, null, null);

    public static MatchOutcome Matched(Claim claim) => new(MatchResult.Matched, claim, null);

    public static MatchOutcome Ambiguous(string reason) => new(MatchResult.Ambiguous, null, reason);
}
