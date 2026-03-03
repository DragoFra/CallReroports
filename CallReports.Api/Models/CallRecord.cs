namespace CallReports.Api.Models;

public sealed class CallRecord
{
    // Colonne minime richieste
    public string? UniqueId { get; init; }
    public DateTime? FullDateTime { get; init; }
    public TimeSpan? StartTime { get; init; }
    public string? Caller { get; init; }
    public string? Called { get; init; }
    public int? DurationSeconds { get; init; }

    // Extra colonne (se arrivano da API)
    public Dictionary<string, object?>? ExtraColumns { get; init; }
}