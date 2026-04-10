namespace HarborClaims.Api.Claims;

// A first notice of loss (FNOL) as it arrives from intake: the policy it is
// reported against, when and what the loss was, and a free-text description.
public record FnolReport(
    string PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description);
