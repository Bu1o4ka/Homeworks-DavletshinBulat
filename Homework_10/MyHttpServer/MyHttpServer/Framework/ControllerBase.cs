using System.Net;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.HttpResponse;

namespace MyHttpServer.Framework;

public class ControllerBase
{
    protected HttpListenerContext Context { get; private set; } = null!;
    protected IUserSessionService SessionService { get; private set; } = null!;
    
    /// <summary>
    /// Инициализирует контроллер для текущего запроса.
    /// </summary>
    /// <param name="context">
    /// Контекст HTTP-запроса.
    /// </param>
    /// <param name="sessionService">
    /// Сервис пользовательских сеансов.
    /// </param>
    public void Initialize(HttpListenerContext context, IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }

    protected JsonResult Json(object obj) => new JsonResult(obj);
    
    protected HtmlResult Html(string html) => new HtmlResult(html);

    protected void SetHttpOnlyCookie(string name, string value, DateTime expires)
    {
        string secure = Context.Request.IsSecureConnection ? "; Secure" : "";
        Context.Response.AppendHeader("Set-Cookie", $"{name}={value}; Path=/; Expires={expires:R}; HttpOnly{secure}");
    }
}
