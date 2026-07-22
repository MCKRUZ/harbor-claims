using System.Collections.Concurrent;

namespace HarborClaims.Api.Claims;

// Reports intake refused to guess about — no policy number to key on, or more than one
// claim in the window. v1 has no un-merge, so an unclear match costs a human a minute
// rather than mangling two policyholders' claims together.
//
// In-memory alongside ClaimsStore; a durable queue is its own spec.
public sealed class ManualReviewQueue
{
    private readonly ConcurrentQueue<ManualReviewItem> _items = new();

    public void Enqueue(FnolReport report, string reason, DateTimeOffset receivedAt) =>
        _items.Enqueue(new ManualReviewItem(report, reason, receivedAt));

    public IReadOnlyList<ManualReviewItem> Pending => [.. _items];
}
