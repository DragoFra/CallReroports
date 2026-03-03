using CallReports.Api.Models;

namespace CallReports.Api.Services;

public sealed class FakeCallExtractionService : ICallExtractionService
{
    public Task<List<CallRecord>> ExtractAsync(SessionInfo session, ExtractFilters filters, CancellationToken ct)
    {
        // Dati DEMO: generiamo MOLTI record, così si testa bene Virtual Scroll.
        // Quantità: proporzionale ai giorni (max 90 giorni).
        var totalDays = (filters.DateTo.DayNumber - filters.DateFrom.DayNumber) + 1;
        totalDays = Math.Max(1, totalDays);

        // ~200 record al giorno, cap a 15000 per non esagerare
        var targetCount = Math.Clamp(totalDays * 200, 200, 15000);

        // Seed deterministico: stessi input => stessi risultati
        var seed = HashCode.Combine(session.Host, session.Login, filters.DateFrom, filters.DateTo, filters.UniqueId, filters.Caller, filters.Called);
        var rng = new Random(seed);

        var results = new List<CallRecord>(targetCount);

        for (int i = 0; i < targetCount; i++)
        {
            ct.ThrowIfCancellationRequested();

            var dayOffset = rng.Next(0, totalDays);
            var date = filters.DateFrom.AddDays(dayOffset);

            // Ora di inizio: se c'è ora precisa usiamola, altrimenti random (o nel range ore se presente)
            TimeOnly startTime;
            if (filters.StartTimeExact is not null)
            {
                startTime = filters.StartTimeExact.Value;
            }
            else if (filters.StartHourFrom is not null && filters.StartHourTo is not null)
            {
                var h = rng.Next(filters.StartHourFrom.Value, filters.StartHourTo.Value + 1);
                var m = rng.Next(0, 60);
                startTime = new TimeOnly(h, m);
            }
            else
            {
                startTime = new TimeOnly(rng.Next(0, 24), rng.Next(0, 60));
            }

            var fullDateTime = date.ToDateTime(startTime);

            var caller = string.IsNullOrWhiteSpace(filters.Caller)
                ? $"+39 3{rng.Next(100000000, 999999999)}"
                : filters.Caller!;

            var called = string.IsNullOrWhiteSpace(filters.Called)
                ? $"Interno {rng.Next(100, 999)}"
                : filters.Called!;

            var durationSeconds = rng.Next(5, 60 * 12); // fino a 12 minuti

            var uniqueId = !string.IsNullOrWhiteSpace(filters.UniqueId)
                ? filters.UniqueId
                : $"UID-{date:yyyyMMdd}-{i + 1:000000}";

            // Extra colonne “simulate”
            var extra = new Dictionary<string, object?>
            {
                ["Esito"] = rng.Next(0, 10) < 8 ? "Risposta" : "Persa",
                ["Trunk"] = $"TRK-{rng.Next(1, 6)}"
            };

            results.Add(new CallRecord
            {
                UniqueId = uniqueId,
                FullDateTime = fullDateTime,
                StartTime = fullDateTime.TimeOfDay,
                Caller = caller,
                Called = called,
                DurationSeconds = durationSeconds,
                ExtraColumns = extra
            });
        }

        return Task.FromResult(results);
    }
}