namespace CallReports.Api.Models;

public sealed class LoginRequest
{
    public required string Host { get; init; }
    public required string Login { get; init; }
    public required string Password { get; init; }
}