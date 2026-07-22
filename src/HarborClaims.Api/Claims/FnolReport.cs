namespace HarborClaims.Api.Claims;

// A first notice of loss (FNOL) as it arrives from intake: the policy it is
// reported against, when and what the loss was, a free-text description, and the
// channel it came in on.
//
// PolicyNumber is nullable because the wire can genuinely omit it — such a report is
// never auto-merged, it routes to manual review (spec 0016). Channel defaults so the
// field stays additive on POST /claims.
public record FnolReport(
    string? PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description,
    Channel Channel = Channel.Unknown);
