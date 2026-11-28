using System.Net;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.HttpResponse;
using MyHttpServer.Services.Authentication;

namespace MyHttpServer.Contollers;

[HttpController("auth")]
internal class AuthController : ControllerBase
{
    [Get("login")]
    public string Login()
    {
        string path = Path.Combine(Directory.GetCurrentDirectory(), "static", "Steam", "login.html");
        if (!File.Exists(path))
            path = Path.Combine(AppContext.BaseDirectory, "static", "Steam", "login.html");

        return File.ReadAllText(path);
    }

    [Post("login")]
    public JsonResult Login(string login, string password)
    {
        if (login != "admin" || password != "admin")
        {
            return new JsonResult(
                new { Success = false, Message = "Неверный логин или пароль" },
                HttpStatusCode.Unauthorized);
        }

        string sessionId = SessionService.CreateSession(1);
        SetHttpOnlyCookie("sessionId", sessionId, DateTime.UtcNow.Add(UserSessionService.Lifetime));
        return Json(new { Success = true, Message = "Вход выполнен" });
    }

    [Post("logout")]
    public JsonResult Logout()
    {
        SessionService.RemoveSession(Context.Request.Cookies["sessionId"]?.Value);
        SetHttpOnlyCookie("sessionId", string.Empty, DateTime.UnixEpoch);
        return Json(new { Success = true, Message = "Выход выполнен" });
    }

}
