using CallReports.Api.Infrastructure;
using CallReports.Api.Models;
using CallReports.Api.Services;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace CallReports.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ExtractController : ControllerBase
{
    private readonly ISessionStore _sessionStore;
    private readonly ICallExtractionService _extractionService;
    private readonly ILogger<ExtractController> _logger;

    public ExtractController(
        ISessionStore sessionStore,
        ICallExtractionService extractionService,
        ILogger<ExtractController> logger)
    {
        _sessionStore = sessionStore;
        _extractionService = extractionService;
        _logger = logger;
    }

    [HttpPost("preview")]
    public async Task<ActionResult<ExtractPreviewResponse>> Preview([FromBody] ExtractPreviewRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.SessionId))
            return BadRequest(new { message = "sessionId è obbligatorio." });

        if (!_sessionStore.TryGet(request.SessionId, out var session))
            return Unauthorized(new { message = "Sessione non valida o scaduta. Rifai login." });

        var validationError = ValidateFilters(request.Filters);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        _logger.LogInformation(
            "Preview requested. Session={SessionId} Host={Host} Login={Login} DateFrom={From} DateTo={To}",
            request.SessionId, session.Host, session.Login, request.Filters.DateFrom, request.Filters.DateTo);

        var results = await _extractionService.ExtractAsync(session, request.Filters, ct);

        return Ok(new ExtractPreviewResponse { Results = results });
    }

    [HttpPost("excel")]
    public async Task<IActionResult> Excel([FromBody] ExtractPreviewRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.SessionId))
            return BadRequest(new { message = "sessionId è obbligatorio." });

        if (!_sessionStore.TryGet(request.SessionId, out var session))
            return Unauthorized(new { message = "Sessione non valida o scaduta. Rifai login." });

        var validationError = ValidateFilters(request.Filters);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        _logger.LogInformation(
            "Excel requested. Session={SessionId} Host={Host} Login={Login} DateFrom={From} DateTo={To}",
            request.SessionId, session.Host, session.Login, request.Filters.DateFrom, request.Filters.DateTo);

        var results = await _extractionService.ExtractAsync(session, request.Filters, ct);

        // Colonne base + extra (unione di tutte le chiavi ExtraColumns)
        var baseColumns = new[]
        {
            "ID univoco", "Data completa", "Inizio", "Chiamante", "Chiamato", "Durata (sec)"
        };

        var extraKeys = results
            .SelectMany(r => r.ExtraColumns?.Keys ?? Enumerable.Empty<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var allColumns = baseColumns.Concat(extraKeys).ToList();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Report");

        int row = 1;

        // Sezione filtri
        ws.Cell(row, 1).Value = "Filtri applicati";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row += 2;

        WriteFilter(ws, ref row, "Da", request.Filters.DateFrom.ToString("yyyy-MM-dd"));
        WriteFilter(ws, ref row, "A", request.Filters.DateTo.ToString("yyyy-MM-dd"));
        WriteFilter(ws, ref row, "ID univoco", request.Filters.UniqueId);
        WriteFilter(ws, ref row, "Ora precisa", request.Filters.StartTimeExact?.ToString("HH:mm"));
        WriteFilter(ws, ref row, "Range ore", FormatHourRange(request.Filters.StartHourFrom, request.Filters.StartHourTo));
        WriteFilter(ws, ref row, "Chiamante", request.Filters.Caller);
        WriteFilter(ws, ref row, "Chiamato", request.Filters.Called);

        row += 2;

        // Header tabella
        int headerRow = row;
        for (int c = 0; c < allColumns.Count; c++)
        {
            ws.Cell(headerRow, c + 1).Value = allColumns[c];
        }
        ws.Range(headerRow, 1, headerRow, allColumns.Count).Style.Font.Bold = true;

        // Righe dati
        int dataRow = headerRow + 1;

        foreach (var r in results)
        {
            ws.Cell(dataRow, 1).Value = r.UniqueId;
            ws.Cell(dataRow, 2).Value = r.FullDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
            ws.Cell(dataRow, 3).Value = r.StartTime?.ToString(@"hh\:mm\:ss");
            ws.Cell(dataRow, 4).Value = r.Caller;
            ws.Cell(dataRow, 5).Value = r.Called;
            ws.Cell(dataRow, 6).Value = r.DurationSeconds;

            // Extra colonne
            for (int k = 0; k < extraKeys.Count; k++)
            {
                var key = extraKeys[k];
                object? val = null;

                if (r.ExtraColumns is not null)
                {
                    // case-insensitive lookup
                    var match = r.ExtraColumns.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
                    val = match.Equals(default(KeyValuePair<string, object?>)) ? null : match.Value;
                }

                ws.Cell(dataRow, 7 + k).Value = val?.ToString();
            }

            dataRow++;
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var bytes = ms.ToArray();

        var fileName = $"CallReport_{request.Filters.DateFrom:yyyyMMdd}_{request.Filters.DateTo:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    private static void WriteFilter(IXLWorksheet ws, ref int row, string label, string? value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 2).Value = string.IsNullOrWhiteSpace(value) ? "(non impostato)" : value;
        row++;
    }

    private static string? FormatHourRange(int? from, int? to)
    {
        if (from is null && to is null) return null;
        if (from is null || to is null) return null;
        return $"{from:00}:00 - {to:00}:59";
    }

    private static string? ValidateFilters(ExtractFilters filters)
    {
        if (filters.DateFrom == default || filters.DateTo == default)
            return "Il range date è obbligatorio (Da e A).";

        if (filters.DateFrom > filters.DateTo)
            return "Il campo 'Da' non può essere dopo 'A'.";

        var days = filters.DateTo.DayNumber - filters.DateFrom.DayNumber + 1;
        if (days > 90)
            return "Range date troppo grande: massimo 90 giorni.";

        if (filters.StartHourFrom is not null && (filters.StartHourFrom < 0 || filters.StartHourFrom > 23))
            return "StartHourFrom deve essere tra 0 e 23.";

        if (filters.StartHourTo is not null && (filters.StartHourTo < 0 || filters.StartHourTo > 23))
            return "StartHourTo deve essere tra 0 e 23.";

        if (filters.StartHourFrom is not null && filters.StartHourTo is not null && filters.StartHourFrom > filters.StartHourTo)
            return "Il range ore non è valido: StartHourFrom deve essere <= StartHourTo.";

        return null;
    }
}