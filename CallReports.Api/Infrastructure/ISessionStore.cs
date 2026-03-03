using CallReports.Api.Models;

namespace CallReports.Api.Infrastructure;

public interface ISessionStore
{
    void Save(SessionInfo session);
    bool TryGet(string sessionId, out SessionInfo session);
    void Invalidate(string sessionId);
}