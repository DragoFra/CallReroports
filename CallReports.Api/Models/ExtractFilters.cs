namespace CallReports.Api.Models;

public sealed class ExtractFilters
{
    // OBBLIGATORIO
    public required DateOnly DateFrom { get; init; }
    public required DateOnly DateTo { get; init; }

    // opzionali
    public string? UniqueId { get; init; }

    // Ora precisa opzionale (es: 09:15)
    public TimeOnly? StartTimeExact { get; init; }

    // Range ore opzionale (es: dalle 09 alle 12)
    public int? StartHourFrom { get; init; } // 0..23
    public int? StartHourTo { get; init; }   // 0..23

    public string? Caller { get; init; }
    public string? Called { get; init; }
}