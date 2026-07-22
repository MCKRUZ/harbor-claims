namespace HarborClaims.Api.Claims;

// The POST /claims body. It is the claim's own shape plus ONE additive field,
// MergedInto — deliberately not an envelope around the claim, so callers that already
// read `response.body.id` keep working when their report merges instead of opening.
// MergedInto is null when a new claim was opened, and the existing claim's id when the
// report joined one (D-07, Luis 5/6).
public record IntakeResponse(
    Guid Id,
    string PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description,
    DateTimeOffset ReceivedAt,
    MergeRecord Reports,
    Guid? MergedInto)
{
    public static IntakeResponse From(Claim claim, Guid? mergedInto) =>
        new(claim.Id,
            claim.PolicyNumber,
            claim.LossDate,
            claim.LossType,
            claim.Description,
            claim.ReceivedAt,
            claim.Reports,
            mergedInto);
}
