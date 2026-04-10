namespace HarborClaims.Api.Claims;

// Intake of first notices of loss.
public sealed class ClaimsService(ClaimsStore store)
{
    // Records a first notice of loss as a claim.
    //
    // Today it opens a NEW claim for every report — including a re-report of a
    // loss already on file, which leaves the same loss adjusted twice in
    // parallel. Spec 0016 (duplicate-claim merge, D-07) changes that: the same
    // loss reported twice must become one claim, never a rejection and never two.
    public Claim Intake(FnolReport report)
    {
        var claim = new Claim(
            Guid.NewGuid(),
            report.PolicyNumber,
            report.LossDate,
            report.LossType,
            report.Description,
            DateTimeOffset.UtcNow);

        return store.Add(claim);
    }
}
