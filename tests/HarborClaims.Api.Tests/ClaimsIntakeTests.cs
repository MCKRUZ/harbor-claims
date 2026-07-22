using System.Net;
using System.Net.Http.Json;
using HarborClaims.Api.Claims;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HarborClaims.Api.Tests;

// Baseline intake behavior: a valid report opens a claim you can read back.
// Duplicate-merge itself lives in DuplicateMergeTests.
//
// Each test builds its own app. These shared one factory via IClassFixture, which meant
// they shared one singleton ClaimsStore — harmless while every report opened its own
// claim, but under 0016 two tests posting the SAME sample loss are one claim by design,
// and the second to run saw a merge. The isolation is the fix; the merge is correct.
public class ClaimsIntakeTests
{
    private static FnolReport SampleReport() =>
        new("HM-100234", new DateOnly(2026, 5, 1), "Water", "Burst pipe, kitchen ceiling");

    [Fact]
    public async Task Intake_ValidReport_OpensAClaim()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/claims", SampleReport());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var claim = await response.Content.ReadFromJsonAsync<Claim>();
        Assert.NotNull(claim);
        Assert.Equal("HM-100234", claim!.PolicyNumber);
        Assert.NotEqual(Guid.Empty, claim.Id);
    }

    [Fact]
    public async Task Intake_ThenFetchById_ReturnsTheSameClaim()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var created = await (await client.PostAsJsonAsync("/claims", SampleReport()))
            .Content.ReadFromJsonAsync<Claim>();
        var fetched = await client.GetFromJsonAsync<Claim>($"/claims/{created!.Id}");

        Assert.Equal(created.Id, fetched!.Id);
    }

    [Fact]
    public async Task FetchById_UnknownClaim_Returns404()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/claims/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
