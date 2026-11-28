using System.Net;
using System.Reflection;
using System.Text;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.HttpResponse;

namespace MyHttpServer.Framework.Handlers;

internal class ControllerHandler(IUserSessionService sessionService) : Handler
{
    public override async Task HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        HttpListenerResponse response = context.Response;
        string path = request.Url.LocalPath.TrimStart('/');
        bool isFile = Path.HasExtension(path);
        if (!isFile)
        {
            var assembly = Assembly.GetExecutingAssembly(); 
            var segments = context.Request.Url.Segments;
            if (segments.Length < 2)
            {
                response.StatusCode = 404;
                await WriteResponseAsync(response, "Контроллер не указан");
                return;
            }
            string controllerName = segments[1].Trim('/');
            string methodName = segments.Length > 2 ? segments[2].Trim('/') : "";
            var controller = assembly.GetTypes()
                .Where(t => Attribute.IsDefined(t, typeof(HttpControllerAttribute)))
                .FirstOrDefault(c =>
                {
                    var attr = c.GetCustomAttribute<HttpControllerAttribute>();
                    return attr != null && attr.Route.Equals(controllerName, StringComparison.OrdinalIgnoreCase);
                });
 
            if (controller == null)
            {
                response.StatusCode = 404;
                await WriteResponseAsync(response, "Контроллер не найден");
                return;
            } 

            var method = controller.GetMethods().FirstOrDefault(m =>
            {
                if (request.HttpMethod.Equals("GET", StringComparison.OrdinalIgnoreCase))
                {
                    var attr = m.GetCustomAttribute<GetAttribute>();
                    return attr != null && attr.Route.Equals(methodName, StringComparison.OrdinalIgnoreCase);
                }
                if (request.HttpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase))
                {
                    var attr = m.GetCustomAttribute<PostAttribute>();
                    return attr != null && attr.Route.Equals(methodName, StringComparison.OrdinalIgnoreCase);
                }
                return false;
            }); 
 
            if (method == null)
            {
                response.StatusCode = 404;
                await WriteResponseAsync(response, "Метод не найден");
                return;
            } 
 
            if (!IsAuthorized(context, controller, method))
            {
                response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response.Close();
                return;
            }

            object[] queryParams;

            if (request.HttpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                string body;
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
                    body = await reader.ReadToEndAsync();

                var form = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = pair.Split('=', 2);
                    form[Uri.UnescapeDataString(kv[0].Replace('+', ' '))] =
                        kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
                }

                queryParams = method.GetParameters()
                    .Select(p => (object)(p.Name != null && form.TryGetValue(p.Name, out var v) ? v : ""))
                    .ToArray();
            }
            else
            {
                queryParams = method.GetParameters()
                    .Select(p => (object)(request.QueryString[p.Name] ?? ""))
                    .ToArray();
            }

            var instance = Activator.CreateInstance(controller);
            if (instance is ControllerBase cb) cb.Initialize(context, sessionService);
            var ret = method.Invoke(instance, queryParams);

            if (ret is Task task)
            {
                await task;
                var taskType = task.GetType();
                if (taskType.IsGenericType)
                    ret = taskType.GetProperty("Result")?.GetValue(task);
                else
                    ret = null;
            }

            if (ret is IHttpResponseTypeResult result)
            {
                byte[] buffer = result.Execute(context);
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer);
                response.Close();
            }
            else
            {
                await WriteResponseAsync(response, ret as string ?? "OK");
            }
        }
        else if (Successor != null)
        {
            await Successor.HandleRequest(context);
        }
        else
        {
            response.StatusCode = 404;
            await WriteResponseAsync(response, "404 Not Found");
        }
        
    }

    /// <summary>
    /// Определяет, разрешён ли доступ к действию контроллера.
    /// </summary>
    /// <param name="context">
    /// Контекст HTTP-запроса.
    /// </param>
    /// <param name="controllerType">
    /// Тип вызываемого контроллера.
    /// </param>
    /// <param name="method">
    /// Вызываемый метод контроллера.
    /// </param>
    /// <returns>
    /// True, если доступ разрешён; иначе false.
    /// </returns>
    private bool IsAuthorized(HttpListenerContext context, Type controllerType, MethodInfo method)
    {
        bool requiresAuthorization = controllerType.IsDefined(typeof(AuthorizeAttribute), true)
            || method.IsDefined(typeof(AuthorizeAttribute), true);
        return !requiresAuthorization || sessionService.GetUserId(context.Request.Cookies["sessionId"]?.Value) is not null;
    }

    private static async Task WriteResponseAsync(HttpListenerResponse response, string content)
    {
        response.ContentType = "text/html; charset=utf-8";
        byte[] buffer = Encoding.UTF8.GetBytes(content);
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
        response.OutputStream.Close();
    }
}
