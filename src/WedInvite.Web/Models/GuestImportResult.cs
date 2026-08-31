namespace WedInvite.Web.Models;

public sealed class GuestImportResult
{
    public List<GuestImportRow> Rows { get; } = [];

    public string? FatalError { get; set; }

    public int Created => Rows.Count(static r => r.Outcome == GuestImportOutcome.Created);

    public int Updated => Rows.Count(static r => r.Outcome == GuestImportOutcome.Updated);

    public int Failed => Rows.Count(static r => r.Outcome == GuestImportOutcome.Failed);

    public bool HasFailures => Failed > 0 || FatalError is not null;
}

public sealed class GuestImportRow
{
    public int LineNumber { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Slug { get; set; }

    public GuestImportOutcome Outcome { get; set; }

    public string? Error { get; set; }
}

public enum GuestImportOutcome
{
    Created = 0,
    Updated = 1,
    Failed = 2,
}
