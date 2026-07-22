namespace HarborClaims.Api.Claims;

// One first notice of loss, kept verbatim as intake received it. A merge appends one
// of these to the claim of record; it never rewrites or removes an earlier one, so
// the trail reconstructs who reported what, when, and from which channel (NFR-07).
public record SourceReport(
    Channel Channel,
    DateTimeOffset ReceivedAt,
    string? PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description)
{
    public static SourceReport From(FnolReport report, DateTimeOffset receivedAt) =>
        new(report.Channel,
            receivedAt,
            report.PolicyNumber,
            report.LossDate,
            report.LossType,
            report.Description);
}
