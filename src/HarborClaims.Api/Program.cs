using HarborClaims.Api.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ClaimsStore>();
builder.Services.AddSingleton<ManualReviewQueue>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ClaimsService>();

var app = builder.Build();

var claims = app.MapGroup("/claims");

// Report a first notice of loss. Returns the claim on file for it — a new one, or the
// one this report joined. A duplicate is a confirmation, never a rejection (D-07):
//   201 Created  — a new claim was opened
//   200 OK       — the report joined an existing claim, `mergedInto` names it
//   202 Accepted — intake would not guess; a human has the report
claims.MapPost("/", (FnolReport report, ClaimsService service) =>
{
    var outcome = service.Intake(report);

    return outcome.Result switch
    {
        IntakeResult.Opened => Results.Created(
            $"/claims/{outcome.Claim!.Id}",
            IntakeResponse.From(outcome.Claim, mergedInto: null)),

        IntakeResult.Merged => Results.Ok(
            IntakeResponse.From(outcome.Claim!, mergedInto: outcome.Claim!.Id)),

        _ => Results.Accepted(value: new
        {
            status = "manual-review",
            reason = outcome.ReviewReason,
        }),
    };
});

// Fetch a claim by id.
claims.MapGet("/{id:guid}", (Guid id, ClaimsStore store) =>
    store.Get(id) is { } claim ? Results.Ok(claim) : Results.NotFound());

// Liveness probe — the dev deploy smoke-checks this after promoting the artifact.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Exposed so the integration tests can spin the app up with WebApplicationFactory.
public partial class Program;
