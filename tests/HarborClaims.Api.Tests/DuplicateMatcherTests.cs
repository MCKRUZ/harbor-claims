using HarborClaims.Api.Claims;

namespace HarborClaims.Api.Tests;

// The match key itself, tested in isolation from storage and HTTP (spec 0016,
// acceptance check 3). These are the tests that fail if anyone "tidies up" a missing
// policy number into an empty string, or turns the 7-day window into a bucket.
public class DuplicateMatcherTests
{
    private static readonly DateOnly LossDay = new(2026, 5, 8);

    private static Claim ClaimOn(string policyNumber, DateOnly lossDate) =>
        new(Guid.NewGuid(),
            policyNumber,
            lossDate,
            "Water",
            "Burst pipe, kitchen ceiling",
            DateTimeOffset.UnixEpoch,
            MergeRecord.Opening(new SourceReport(
                Channel.Portal, DateTimeOffset.UnixEpoch, policyNumber, lossDate, "Water", "Burst pipe")));

    private static FnolReport ReportOn(string? policyNumber, DateOnly lossDate) =>
        new(policyNumber, lossDate, "Water", "Water through the ceiling", Channel.Phone);

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(7)]   // the window is inclusive at the boundary
    [InlineData(-7)]
    public void Match_LossDateWithinSevenDays_MatchesTheClaim(int dayOffset)
    {
        var claim = ClaimOn("HM-100234", LossDay);

        var outcome = DuplicateMatcher.Match(ReportOn("HM-100234", LossDay.AddDays(dayOffset)), [claim]);

        Assert.Equal(MatchResult.Matched, outcome.Result);
        Assert.Equal(claim.Id, outcome.Claim!.Id);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(-8)]
    [InlineData(30)]
    public void Match_LossDateOutsideSevenDays_DoesNotMatch(int dayOffset)
    {
        var claim = ClaimOn("HM-100234", LossDay);

        var outcome = DuplicateMatcher.Match(ReportOn("HM-100234", LossDay.AddDays(dayOffset)), [claim]);

        Assert.Equal(MatchResult.NoMatch, outcome.Result);
    }

    [Fact]
    public void Match_DifferentPolicyNumberSameLossDate_DoesNotMatch()
    {
        var claim = ClaimOn("HM-100234", LossDay);

        var outcome = DuplicateMatcher.Match(ReportOn("HM-999999", LossDay), [claim]);

        Assert.Equal(MatchResult.NoMatch, outcome.Result);
    }

    // The window is relative to each candidate's own loss date, so it cannot be a bucket.
    // A DayNumber / 7 (or calendar-week) key would split these two days apart.
    [Fact]
    public void Match_TwoDaysApartAcrossAWeekBoundary_StillMatches()
    {
        var claim = ClaimOn("HM-100234", new DateOnly(2026, 5, 7));   // Thursday

        var outcome = DuplicateMatcher.Match(ReportOn("HM-100234", new DateOnly(2026, 5, 9)), [claim]);

        Assert.Equal(MatchResult.Matched, outcome.Result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Match_MissingPolicyNumber_IsNotEligibleForMerging(string? policyNumber)
    {
        var claim = ClaimOn("HM-100234", LossDay);

        var outcome = DuplicateMatcher.Match(ReportOn(policyNumber, LossDay), [claim]);

        Assert.Equal(MatchResult.NotEligible, outcome.Result);
        Assert.Equal("missing-policy-number", outcome.Reason);
    }

    // The trap named in the spec: if a missing policy number were normalized to "", every
    // no-policy report would share one bucket and unrelated reporters would merge.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void KeyFor_MissingPolicyNumber_ThrowsRatherThanProducingAnEmptyBucket(string? policyNumber)
    {
        Assert.Throws<ArgumentException>(() => DuplicateMatcher.KeyFor(policyNumber));
    }

    [Theory]
    [InlineData("hm-100234")]
    [InlineData("  HM-100234  ")]
    public void Match_PolicyNumberDifferingByCaseOrWhitespace_StillMatches(string reported)
    {
        var claim = ClaimOn("HM-100234", LossDay);

        var outcome = DuplicateMatcher.Match(ReportOn(reported, LossDay), [claim]);

        Assert.Equal(MatchResult.Matched, outcome.Result);
    }

    [Fact]
    public void Match_TwoClaimsInsideTheWindow_IsAmbiguousRatherThanAGuess()
    {
        var earlier = ClaimOn("HM-100234", new DateOnly(2026, 5, 1));
        var later = ClaimOn("HM-100234", new DateOnly(2026, 5, 9));

        var outcome = DuplicateMatcher.Match(ReportOn("HM-100234", new DateOnly(2026, 5, 5)), [earlier, later]);

        Assert.Equal(MatchResult.Ambiguous, outcome.Result);
        Assert.Null(outcome.Claim);
    }
}
