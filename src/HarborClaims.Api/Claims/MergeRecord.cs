namespace HarborClaims.Api.Claims;

// The append-only trail of every report that landed on one claim. Entry 0 is the
// report that opened the claim; each merge appends exactly one more.
//
// Append returns a NEW record over a NEW list — entries are never mutated, reordered
// or removed. A merge that overwrote the list (Reports = [existing, joined]) would
// still look right for the second report and quietly lose the first on the third.
public record MergeRecord(IReadOnlyList<SourceReport> SourceReports)
{
    public static MergeRecord Opening(SourceReport first) => new([first]);

    public MergeRecord Append(SourceReport joined) => new([.. SourceReports, joined]);
}
