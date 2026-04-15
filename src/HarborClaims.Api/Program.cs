using HarborClaims.Api.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ClaimsStore>();
builder.Services.AddScoped<ClaimsService>();

var app = builder.Build();

var claims = app.MapGroup("/claims");

// Report a first notice of loss. Returns the claim on file for it.
claims.MapPost("/", (FnolReport report, ClaimsService service) =>
{
    var claim = service.Intake(report);
    return Results.Created($"/claims/{claim.Id}", claim);
});

// Fetch a claim by id.
claims.MapGet("/{id:guid}", (Guid id, ClaimsStore store) =>
    store.Get(id) is { } claim ? Results.Ok(claim) : Results.NotFound());

// Liveness probe — the dev deploy smoke-checks this after promoting the artifact.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Exposed so the integration tests can spin the app up with WebApplicationFactory.
public partial class Program;
