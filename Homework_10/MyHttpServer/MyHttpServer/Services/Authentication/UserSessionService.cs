using System.Collections.Concurrent;
using MyHttpServer.Framework.Authentication;

namespace MyHttpServer.Services.Authentication;

/// <summary>
/// Реализует управление пользовательскими сеансами
/// с хранением данных в оперативной памяти.
/// </summary>
public sealed class UserSessionService : IUserSessionService
{
    internal static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly TimeProvider _clock;
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();

    public UserSessionService() : this(TimeProvider.System) { }

    internal UserSessionService(TimeProvider clock)
    {
        _clock = clock;
    }

    /// <inheritdoc />
    public string CreateSession(int userId)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        var session = new SessionInfo(userId, _clock.GetUtcNow().Add(Lifetime));
        if (!_sessions.TryAdd(sessionId, session))
            throw new InvalidOperationException("Не удалось создать уникальный сеанс.");

        return sessionId;
    }

    /// <inheritdoc />
    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !_sessions.TryGetValue(sessionId, out var session))
            return null;

        if (session.ExpiresAt > _clock.GetUtcNow())
            return session.UserId;

        RemoveSession(sessionId);
        return null;
    }

    /// <inheritdoc />
    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
            _sessions.TryRemove(sessionId, out _);
    }

    /// <summary>
    /// Содержит информацию о пользовательском сеансе.
    /// </summary>
    /// <param name="UserId">
    /// Идентификатор пользователя.
    /// </param>
    /// <param name="ExpiresAt">
    /// Момент окончания действия сеанса.
    /// </param>
    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}
