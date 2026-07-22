namespace HarborClaims.Api.Claims;

// A claim on file: a first notice of loss that intake has accepted and assigned
// an id. ReceivedAt is when Harbor first recorded the loss.
//
// PolicyNumber, LossDate and ReceivedAt belong to the claim OF RECORD and are never
// rewritten by a merge — only Reports grows. That keeps the 7-day duplicate window
// anchored to the original loss date instead of drifting forward with each join.
public record Claim(
    Guid Id,
    string PolicyNumber,
    DateOnly LossDate,
    string LossType,
    string Description,
    DateTimeOffset ReceivedAt,
    MergeRecord Reports);
