namespace HarborClaims.Api.Claims;

// A report intake would not auto-merge, waiting on a human. Reason is the machine
// reason it landed here ("missing-policy-number" | "ambiguous-match").
public record ManualReviewItem(FnolReport Report, string Reason, DateTimeOffset ReceivedAt);
