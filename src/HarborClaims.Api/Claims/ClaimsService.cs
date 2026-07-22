namespace HarborClaims.Api.Claims;

// Intake of first notices of loss.
public sealed class ClaimsService(ClaimsStore store, ManualReviewQueue manualReview, TimeProvider clock)
{
    // Records a first notice of loss.
    //
    // The same loss reported twice becomes ONE claim (D-07): a report that matches a
    // claim already on file joins it instead of opening a second one, and is answered
    // with a confirmation rather than a rejection. Where the match is unclear — no
    // policy number to key on, or more than one claim in the window — intake refuses to
    // guess and hands the report to a human, because v1 has no un-merge.
    public IntakeOutcome Intake(FnolReport report)
    {
        var receivedAt = clock.GetUtcNow();
        var source = SourceReport.From(report, receivedAt);

        // The decision runs inside the store's gate so that nothing else takes in a
        // report on this policy between matching and writing.
        var outcome = store.Intake(report.PolicyNumber, candidates =>
        {
            var match = DuplicateMatcher.Match(report, candidates);

            return match.Result switch
            {
                // Join the claim of record: only Reports grows. Its PolicyNumber,
                // LossDate and ReceivedAt stay as first recorded, so the 7-day window
                // stays anchored to the original loss instead of walking forward.
                MatchResult.Matched => IntakeOutcome.Merged(
                    match.Claim! with { Reports = match.Claim.Reports.Append(source) }),

                MatchResult.NoMatch => IntakeOutcome.Opened(new Claim(
                    Guid.NewGuid(),
                    // Non-null: NoMatch is only reachable once the report is eligible.
                    report.PolicyNumber!,
                    report.LossDate,
                    report.LossType,
                    report.Description,
                    receivedAt,
                    MergeRecord.Opening(source))),

                // NotEligible | Ambiguous — a human decides.
                _ => IntakeOutcome.ManualReview(match.Reason!),
            };
        });

        if (outcome.Result is IntakeResult.RoutedToManualReview)
        {
            manualReview.Enqueue(report, outcome.ReviewReason!, receivedAt);
        }

        return outcome;
    }
}
