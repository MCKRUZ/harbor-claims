namespace HarborClaims.Api.Claims;

// Intake of first notices of loss.
public sealed class ClaimsService(ClaimsStore store)
{
    /// <summary>
    /// Records a first notice of loss as a claim.
    /// <para>
    /// Today it opens a NEW claim for every report — including a re-report of a loss already on
    /// file, which leaves the same loss adjusted twice in parallel. This is the <b>D-07</b>
    /// duplicate-merge seam: spec 0016 changes it so the same loss reported twice becomes one
    /// claim, never a rejection and never two.
    /// </para>
    /// </summary>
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
