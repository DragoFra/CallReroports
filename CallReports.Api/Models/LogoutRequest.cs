namespace CallReports.Api.Models;

public sealed class LogoutRequest
{
    public required string SessionId { get; init; }
}