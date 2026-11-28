using MyHttpServer.Services.Authentication;

namespace MyHttpServer.Tests;

[TestClass]
public class SessionTests
{
    [TestMethod]
    public void CreateSession_ReturnsUniqueIdsAndFindsUsers()
    {
        var sessions = new UserSessionService();
        string first = sessions.CreateSession(1);
        string second = sessions.CreateSession(2);

        Assert.IsFalse(string.IsNullOrWhiteSpace(first));
        Assert.AreNotEqual(first, second);
        Assert.AreEqual(1, sessions.GetUserId(first));
        Assert.AreEqual(2, sessions.GetUserId(second));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("unknown")]
    public void GetUserId_RejectsMissingOrUnknownId(string? sessionId)
    {
        Assert.IsNull(new UserSessionService().GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_RejectsExpiredSession()
    {
        var clock = new TestClock();
        var sessions = new UserSessionService(clock);
        string sessionId = sessions.CreateSession(1);
        clock.Now += TimeSpan.FromMinutes(30);

        Assert.IsNull(sessions.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_InvalidatesId()
    {
        var sessions = new UserSessionService();
        string sessionId = sessions.CreateSession(1);
        sessions.RemoveSession(sessionId);

        Assert.IsNull(sessions.GetUserId(sessionId));
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
