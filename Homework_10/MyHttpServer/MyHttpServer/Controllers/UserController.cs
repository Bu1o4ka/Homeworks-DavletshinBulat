using MyHttpServer.Framework;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.HttpResponse;

namespace MyHttpServer.Controllers;

[HttpController("user")]
internal class UserController : ControllerBase
{
    [Get("profile")]
    [Authorize]
    public HtmlResult Profile()
    {
        return Html("""
            <!doctype html>
            <html lang="ru">
            <meta charset="utf-8">
            <title>Личный кабинет</title>
            <h1>Личный кабинет</h1>
            <form method="post" action="/auth/logout">
                <button type="submit">Выйти</button>
            </form>
            </html>
            """);
    }
}
