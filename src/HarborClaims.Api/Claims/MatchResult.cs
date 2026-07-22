namespace HarborClaims.Api.Claims;

// What the duplicate matcher concluded about a new report.
public enum MatchResult
{
    // No usable match key — the report cannot be compared to anything (no policy number).
    NotEligible,

    // Keyed and compared; nothing on file matches. Open a new claim.
    NoMatch,

    // Exactly one claim on file matches. Join it.
    Matched,

    // More than one claim matches. v1 has no un-merge, so a human decides.
    Ambiguous,
}
