using MyHttpServer.Framework;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.HttpResponse;

namespace MyHttpServer.Controllers;

[HttpController("cookie")]
internal class CookieController : ControllerBase
{
    [Get("set")]
    public HtmlResult Set()
    {
        SetHttpOnlyCookie("testCookie", "HelloWorld", DateTime.UtcNow.AddMinutes(30));
        return Html("<h1>Cookie установлена</h1>");
    }

    [Get("get")]
    public JsonResult Get()
    {
        return Json(new { Value = Context.Request.Cookies["testCookie"]?.Value });
    }

    [Get("delete")]
    public HtmlResult Delete()
    {
        SetHttpOnlyCookie("testCookie", string.Empty, DateTime.UnixEpoch);
        return Html("<h1>Cookie удалена</h1>");
    }
}
