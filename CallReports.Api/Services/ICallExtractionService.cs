using CallReports.Api.Models;

namespace CallReports.Api.Services;

public interface ICallExtractionService
{
    Task<List<CallRecord>> ExtractAsync(SessionInfo session, ExtractFilters filters, CancellationToken ct);
}