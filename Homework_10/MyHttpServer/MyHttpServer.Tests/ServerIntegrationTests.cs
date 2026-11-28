using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net;
using System.Text.Json;

namespace MyHttpServer.Tests;

[TestClass]
public class ServerIntegrationTests
{
    private static HttpServer _server = null!;
    private static Task _serverTask = null!;
    private static HttpClient _client = null!;
    private const string Port = "9997";

    [ClassInitialize]
    public static void Setup(TestContext context)
    {
        _server = new HttpServer();
        _serverTask = _server.Start(new Server { Port = Port });
        if (_serverTask.IsCompleted)
            _serverTask.GetAwaiter().GetResult();

        _client = new HttpClient { BaseAddress = new Uri($"http://localhost:{Port}/") };
    }

    [ClassCleanup]
    public static async Task Cleanup()
    {
        _client?.Dispose();
        _server.Stop();
        await _serverTask;
    }

    [DataTestMethod]
    [DataRow("unknown/route")]
    [DataRow("api/v1/users")]
    [DataRow("home-work/unknown")]
    public async Task Server_404(string route)
    {
        var res = await _client.GetAsync(route);
        Assert.IsTrue(res.StatusCode == HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Server_Get_Auth()
    {
        var res = await _client.GetAsync("auth/login");
        Assert.IsTrue(res.StatusCode == HttpStatusCode.OK);
        StringAssert.Contains(await res.Content.ReadAsStringAsync(), "action=\"/auth/login\"");
    }

    [TestMethod]
    public async Task Server_Login_Profile_Logout()
    {
        using var handler = new HttpClientHandler();
        using var client = new HttpClient(handler) { BaseAddress = _client.BaseAddress };
        var origin = client.BaseAddress!;

        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.GetAsync("user/profile")).StatusCode);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["login"] = "admin",
            ["password"] = "admin"
        });
        using var login = await client.PostAsync("auth/login", form);
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        Assert.AreEqual("application/json", login.Content.Headers.ContentType?.MediaType);
        using var result = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.IsTrue(result.RootElement.GetProperty("Success").GetBoolean());

        var cookie = handler.CookieContainer.GetCookies(origin)["sessionId"];
        Assert.IsNotNull(cookie);
        Assert.IsTrue(cookie.HttpOnly);
        using var profile = await client.GetAsync("user/profile");
        Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
        StringAssert.Contains(await profile.Content.ReadAsStringAsync(), "<h1>Личный кабинет</h1>");

        Assert.AreEqual(HttpStatusCode.OK, (await client.PostAsync("auth/logout", null)).StatusCode);
        Assert.IsNull(handler.CookieContainer.GetCookies(origin)["sessionId"]);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.GetAsync("user/profile")).StatusCode);

        using var replay = new HttpRequestMessage(HttpMethod.Get, "user/profile");
        replay.Headers.Add("Cookie", $"sessionId={cookie.Value}");
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await client.SendAsync(replay)).StatusCode);
    }

    [TestMethod]
    public async Task Server_TestCookie_Set_Get_Delete()
    {
        using var handler = new HttpClientHandler();
        using var client = new HttpClient(handler) { BaseAddress = _client.BaseAddress };

        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync("cookie/set")).StatusCode);
        using var before = JsonDocument.Parse(await client.GetStringAsync("cookie/get"));
        Assert.AreEqual("HelloWorld", before.RootElement.GetProperty("Value").GetString());

        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync("cookie/delete")).StatusCode);
        using var after = JsonDocument.Parse(await client.GetStringAsync("cookie/get"));
        Assert.AreEqual(JsonValueKind.Null, after.RootElement.GetProperty("Value").ValueKind);
    }

    [TestMethod]
    public async Task Server_ServesSteamStyles()
    {
        using var response = await _client.GetAsync("static/Steam/style.css");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/css", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Server_Get_Homework()
    {
        var res = await _client.GetAsync("home-work/send?to=invalid-email");
        Assert.IsTrue(res.StatusCode == HttpStatusCode.OK);
    }
}
