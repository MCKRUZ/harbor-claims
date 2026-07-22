using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HarborClaims.Api.Claims;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HarborClaims.Api.Tests;

// Spec 0016 (D-07): the same loss reported twice becomes ONE claim — never a
// rejection, never two claims adjusted in parallel. Each test spins up its own app:
// ClaimsStore is a singleton, so a shared factory would let one test's claim become
// another test's merge candidate.
public class DuplicateMergeTests
{
    private static readonly DateOnly LossDay = new(2026, 5, 1);

    private static FnolReport Report(
        string? policyNumber = "HM-100234",
        int lossDayOffset = 0,
        string description = "Burst pipe, kitchen ceiling",
        Channel channel = Channel.Portal) =>
        new(policyNumber, LossDay.AddDays(lossDayOffset), "Water", description, channel);

    private static async Task<(HttpResponseMessage Response, IntakeResponse Body)> Post(
        HttpClient client, FnolReport report)
    {
        var response = await client.PostAsJsonAsync("/claims", report);
        var body = await response.Content.ReadFromJsonAsync<IntakeResponse>();
        Assert.NotNull(body);
        return (response, body!);
    }

    // ---- Acceptance check 1: same policy + 7-day window returns the existing id -----

    [Fact]
    public async Task Intake_SecondReportSamePolicyWithin7Days_Returns200WithExistingClaimId()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report(channel: Channel.Portal));
        var (second, joined) = await Post(client, Report(lossDayOffset: 2, channel: Channel.Phone));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(first.Id, joined.Id);
    }

    [Fact]
    public async Task Intake_SecondReportExactly7DaysApart_MergesIntoExistingClaim()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report());
        var (second, joined) = await Post(client, Report(lossDayOffset: 7));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(first.Id, joined.Id);
    }

    [Fact]
    public async Task Intake_SecondReportEightDaysApart_OpensASecondClaim()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report());
        var (second, opened) = await Post(client, Report(lossDayOffset: 8));

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotEqual(first.Id, opened.Id);
    }

    // Two callers describe one loss differently. LossType and Description are NOT part
    // of the match key, so this still has to converge on one claim.
    [Fact]
    public async Task Intake_SecondReportSamePolicyDifferentDescription_StillMerges()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report(description: "Burst pipe, kitchen ceiling"));
        var (_, joined) = await Post(client, Report(description: "Water coming through the kitchen ceiling"));

        Assert.Equal(first.Id, joined.Id);
    }

    // ---- Acceptance check 2: a confirmation, never a 4xx rejection -----------------

    [Fact]
    public async Task Intake_DuplicateReport_Returns200WithMergedIntoAndNeverA4xx()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report());
        var (second, joined) = await Post(client, Report(lossDayOffset: 1));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False((int)second.StatusCode is >= 400 and < 500,
            $"a re-reported loss must be confirmed, not rejected — got {(int)second.StatusCode}");
        Assert.Equal(first.Id, joined.MergedInto);
    }

    [Fact]
    public async Task Intake_NewClaim_Returns201WithNoMergedIntoIndicator()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (response, opened) = await Post(client, Report());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(opened.MergedInto);
    }

    // ---- Acceptance check 3: the match key --------------------------------------------

    [Fact]
    public async Task Intake_DifferentPolicyNumbers_NeverMerge()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report(policyNumber: "HM-100234"));
        var (second, other) = await Post(client, Report(policyNumber: "HM-777001"));

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotEqual(first.Id, other.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Intake_BlankPolicyNumber_RoutesToManualReviewInsteadOfMerging(string? policyNumber)
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/claims", Report(policyNumber: policyNumber));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ManualReviewBody>();
        Assert.Equal("manual-review", body!.Status);
        Assert.Equal("missing-policy-number", body.Reason);
    }

    // THE TRAP the spec names. If a missing policy number were normalized to "" before
    // keying, these two unrelated reporters would land in one bucket and the second
    // would merge into the first — two strangers' losses in one claim.
    [Fact]
    public async Task Intake_TwoReportsBothMissingPolicyNumber_DoNotMergeWithEachOther()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/claims", Report(policyNumber: null, description: "Reporter A"));
        var second = await client.PostAsJsonAsync("/claims", Report(policyNumber: "", description: "Reporter B"));

        // Both went to a human. Had they shared a "" bucket, the second would be a
        // 200 carrying the first reporter's claim id.
        foreach (var response in new[] { first, second })
        {
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<ManualReviewBody>();
            Assert.Equal("missing-policy-number", body!.Reason);

            // No claim was opened, so there is no claim id to hand back — and nothing
            // for the other reporter's report to have been absorbed into.
            using var raw = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.False(raw.RootElement.TryGetProperty("id", out _));
            Assert.False(raw.RootElement.TryGetProperty("mergedInto", out _));
        }
    }

    [Theory]
    [InlineData("hm-100234")]
    [InlineData("  HM-100234  ")]
    public async Task Intake_PolicyNumberDifferingByCaseOrWhitespace_Merges(string reported)
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report(policyNumber: "HM-100234"));
        var (second, joined) = await Post(client, Report(policyNumber: reported));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(first.Id, joined.Id);
    }

    // ---- Acceptance check 4: the append-only merge record ----------------------------

    [Fact]
    public async Task Intake_Merge_MergeRecordHoldsBothSourceReportsChannelAndReceivedAt()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        await Post(client, Report(channel: Channel.Portal, description: "Reported on the portal"));
        var (_, joined) = await Post(client, Report(lossDayOffset: 1, channel: Channel.Phone, description: "Called it in"));

        var reports = joined.Reports.SourceReports;
        Assert.Equal(2, reports.Count);
        Assert.Equal(Channel.Portal, reports[0].Channel);
        Assert.Equal(Channel.Phone, reports[1].Channel);
        Assert.All(reports, r => Assert.NotEqual(default, r.ReceivedAt));
        Assert.Equal("Reported on the portal", reports[0].Description);
        Assert.Equal("Called it in", reports[1].Description);
    }

    // Append-only means entry 0 is byte-identical after later merges — the check a naive
    // `Reports = [existing, joined]` overwrite passes on the second report and fails here.
    [Fact]
    public async Task Intake_ThirdReport_AppendsWithoutRewritingEarlierEntries()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        await Post(client, Report(channel: Channel.Portal, description: "First: portal"));
        var (_, afterSecond) = await Post(client, Report(lossDayOffset: 1, channel: Channel.Phone, description: "Second: phone"));
        var entryZeroBefore = afterSecond.Reports.SourceReports[0];

        var (_, afterThird) = await Post(client, Report(lossDayOffset: 2, channel: Channel.Email, description: "Third: email"));

        Assert.Equal(3, afterThird.Reports.SourceReports.Count);
        Assert.Equal(entryZeroBefore, afterThird.Reports.SourceReports[0]);
        Assert.Equal(Channel.Email, afterThird.Reports.SourceReports[2].Channel);
    }

    // ---- Acceptance check 5: a merge never deletes a report --------------------------

    [Fact]
    public async Task Intake_AfterMerge_GetClaimByIdReturnsBothSourceReports()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var (_, first) = await Post(client, Report(channel: Channel.Portal, description: "Reporter A"));
        await Post(client, Report(lossDayOffset: 3, channel: Channel.Email, description: "Reporter B"));

        var onFile = await client.GetFromJsonAsync<Claim>($"/claims/{first.Id}");

        Assert.Equal(2, onFile!.Reports.SourceReports.Count);
        Assert.Contains(onFile.Reports.SourceReports, r => r.Description == "Reporter A");
        Assert.Contains(onFile.Reports.SourceReports, r => r.Description == "Reporter B");
    }

    [Fact]
    public async Task Intake_TwoOpenClaimsBothWithinWindow_RoutesToManualReviewAndMutatesNeither()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        // 8 days apart, so these two stay separate claims...
        var (_, earlier) = await Post(client, Report(lossDayOffset: 0));
        var (_, later) = await Post(client, Report(lossDayOffset: 8));
        Assert.NotEqual(earlier.Id, later.Id);

        // ...and this one sits 4 days from each: ambiguous, so a human decides.
        var response = await client.PostAsJsonAsync("/claims", Report(lossDayOffset: 4));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ManualReviewBody>();
        Assert.Equal("ambiguous-match", body!.Reason);

        foreach (var untouched in new[] { earlier.Id, later.Id })
        {
            var onFile = await client.GetFromJsonAsync<Claim>($"/claims/{untouched}");
            Assert.Single(onFile!.Reports.SourceReports);
        }
    }

    // The whole point of 0016 is "exactly one claim per loss". Match-then-write spans a
    // read and a write, so without a gate two simultaneous duplicates both open a claim.
    [Fact]
    public async Task Intake_ConcurrentDuplicateReports_OpenExactlyOneClaim()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 16).Select(_ => client.PostAsJsonAsync("/claims", Report())));

        var ids = new HashSet<Guid>();
        foreach (var response in responses)
        {
            var body = await response.Content.ReadFromJsonAsync<IntakeResponse>();
            ids.Add(body!.Id);
        }

        Assert.Single(ids);
    }

    private sealed record ManualReviewBody(string Status, string Reason);
}
