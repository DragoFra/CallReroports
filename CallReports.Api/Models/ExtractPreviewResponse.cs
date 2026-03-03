namespace CallReports.Api.Models;

public sealed class ExtractPreviewResponse
{
    public required List<CallRecord> Results { get; init; } = [];
}