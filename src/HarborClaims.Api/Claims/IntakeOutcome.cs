namespace HarborClaims.Api.Claims;

// The result of taking in one FNOL. Claim is the claim of record for Opened and
// Merged; ReviewReason is set only when a human has to decide.
public sealed record IntakeOutcome(IntakeResult Result, Claim? Claim, string? ReviewReason)
{
    public static IntakeOutcome Opened(Claim claim) => new(IntakeResult.Opened, claim, null);

    public static IntakeOutcome Merged(Claim claim) => new(IntakeResult.Merged, claim, null);

    public static IntakeOutcome ManualReview(string reason) =>
        new(IntakeResult.RoutedToManualReview, null, reason);
}
