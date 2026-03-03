namespace CallReports.Api.Models;

public sealed class ExtractPreviewRequest
{
    public required string SessionId { get; init; }
    public required ExtractFilters Filters { get; init; }
}