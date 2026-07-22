namespace HarborClaims.Api.Tests;

// A TimeProvider the tests own, so ReceivedAt is an asserted value rather than
// whatever the wall clock said. Hand-rolled rather than pulling in
// Microsoft.Extensions.TimeProvider.Testing — a package install is confirm-required
// under spec 0016's permissions, and this is fifteen lines.
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; private set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}
