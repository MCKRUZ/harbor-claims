using HarborClaims.Api.Claims;

namespace HarborClaims.Api.Tests;

// Intake at the service seam, with a clock the test owns. Covers what the HTTP surface
// cannot see: that a report intake refused to guess about actually lands on the
// manual-review queue, and that a merge leaves the claim of record's own fields alone.
public class IntakeManualReviewTests
{
    private static readonly DateTimeOffset Noon = new(2026, 5, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly LossDay = new(2026, 5, 1);

    private static (ClaimsService Service, ManualReviewQueue Queue, FixedTimeProvider Clock) Intake()
    {
        var clock = new FixedTimeProvider(Noon);
        var queue = new ManualReviewQueue();
        return (new ClaimsService(new ClaimsStore(), queue, clock), queue, clock);
    }

    private static FnolReport Report(string? policyNumber = "HM-100234", int lossDayOffset = 0) =>
        new(policyNumber, LossDay.AddDays(lossDayOffset), "Water", "Burst pipe", Channel.Phone);

    [Fact]
    public void Intake_MissingPolicyNumber_EnqueuesForReviewAndOpensNoClaim()
    {
        var (service, queue, _) = Intake();

        var outcome = service.Intake(Report(policyNumber: null));

        Assert.Equal(IntakeResult.RoutedToManualReview, outcome.Result);
        Assert.Null(outcome.Claim);
        var queued = Assert.Single(queue.Pending);
        Assert.Equal("missing-policy-number", queued.Reason);
        Assert.Equal(Channel.Phone, queued.Report.Channel);
    }

    [Fact]
    public void Intake_AmbiguousMatch_EnqueuesForReviewWithTheReason()
    {
        var (service, queue, _) = Intake();
        service.Intake(Report(lossDayOffset: 0));
        service.Intake(Report(lossDayOffset: 8));

        var outcome = service.Intake(Report(lossDayOffset: 4));

        Assert.Equal(IntakeResult.RoutedToManualReview, outcome.Result);
        var queued = Assert.Single(queue.Pending);
        Assert.Equal("ambiguous-match", queued.Reason);
    }

    [Fact]
    public void Intake_MergedReport_StampsTheJoiningReportWithItsOwnReceivedAt()
    {
        var (service, _, clock) = Intake();
        service.Intake(Report());

        clock.Advance(TimeSpan.FromHours(6));
        var outcome = service.Intake(Report(lossDayOffset: 1));

        var reports = outcome.Claim!.Reports.SourceReports;
        Assert.Equal(Noon, reports[0].ReceivedAt);
        Assert.Equal(Noon.AddHours(6), reports[1].ReceivedAt);
    }

    // A merge must not drag the claim of record's loss date forward, or the 7-day window
    // would walk: three reports a week apart each time would chain into one claim.
    [Fact]
    public void Intake_MergedReport_LeavesTheClaimOfRecordsOwnFieldsUnchanged()
    {
        var (service, _, clock) = Intake();
        var opened = service.Intake(Report()).Claim!;

        clock.Advance(TimeSpan.FromDays(1));
        var merged = service.Intake(Report(lossDayOffset: 5)).Claim!;

        Assert.Equal(opened.Id, merged.Id);
        Assert.Equal(opened.LossDate, merged.LossDate);
        Assert.Equal(opened.ReceivedAt, merged.ReceivedAt);
        Assert.Equal(opened.Description, merged.Description);
    }

    [Fact]
    public void Intake_ReportsChainingBeyondTheWindow_DoNotWalkIntoOneClaim()
    {
        var (service, _, _) = Intake();

        var first = service.Intake(Report(lossDayOffset: 0)).Claim!;
        var second = service.Intake(Report(lossDayOffset: 7)).Claim!;   // merges into first
        var third = service.Intake(Report(lossDayOffset: 14));          // 14 days from the claim of record

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(IntakeResult.Opened, third.Result);
        Assert.NotEqual(first.Id, third.Claim!.Id);
    }
}
