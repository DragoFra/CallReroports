namespace CallReports.Api.Models;

public sealed class SessionInfo
{
    public required string SessionId { get; init; }
    public required string Host { get; init; }
    public required string Login { get; init; }

    // Temporaneo: nel prossimo step decidiamo come evitare di tenerla in chiaro.
    public required string Password { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}