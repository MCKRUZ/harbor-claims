using System.Net;
using System.Net.Http.Json;
using HarborClaims.Api.Claims;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HarborClaims.Api.Tests;

// Intake behavior as it stands BEFORE spec 0016. Duplicate-merge is 0016's job;
// these lock in that a valid report opens a claim you can read back.
public class ClaimsIntakeTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static FnolReport SampleReport() =>
        new("HM-100234", new DateOnly(2026, 5, 1), "Water", "Burst pipe, kitchen ceiling");

    [Fact]
    public async Task Intake_ValidReport_OpensAClaim()
    {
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
        var client = factory.CreateClient();

        var created = await (await client.PostAsJsonAsync("/claims", SampleReport()))
            .Content.ReadFromJsonAsync<Claim>();
        var fetched = await client.GetFromJsonAsync<Claim>($"/claims/{created!.Id}");

        Assert.Equal(created.Id, fetched!.Id);
    }

    [Fact]
    public async Task FetchById_UnknownClaim_Returns404()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/claims/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
