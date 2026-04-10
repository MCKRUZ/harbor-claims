namespace HarborClaims.Api.Claims;

// A claim on file: a first notice of loss that intake has accepted and assigned
// an id. ReceivedAt is when Harbor first recorded the loss.
public record Claim(
    Guid Id,
    string PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description,
    DateTimeOffset ReceivedAt);
