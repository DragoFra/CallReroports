namespace CallReports.Api.Services;

public interface IKalliopeClient
{
    Task<bool> TestConnectionAsync(string host, string login, string password, CancellationToken ct);
}