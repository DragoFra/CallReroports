using System.Collections.Concurrent;
using CallReports.Api.Models;

namespace CallReports.Api.Infrastructure;

public sealed class InMemorySessionStore : ISessionStore
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();

    public void Save(SessionInfo session)
    {
        _sessions[session.SessionId] = session;
    }

    public bool TryGet(string sessionId, out SessionInfo session)
    {
        return _sessions.TryGetValue(sessionId, out session!);
    }

    public void Invalidate(string sessionId)
    {
        _sessions.TryRemove(sessionId, out _);
    }
}