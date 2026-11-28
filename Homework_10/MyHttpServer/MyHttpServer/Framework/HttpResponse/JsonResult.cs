using System.Net;
using System.Text;
using System.Text.Json;

namespace MyHttpServer.Framework.HttpResponse;

public class JsonResult(object data, HttpStatusCode statusCode = HttpStatusCode.OK) : IHttpResponseTypeResult
{
    public byte[] Execute(HttpListenerContext context)
    {
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        return JsonSerializer.SerializeToUtf8Bytes(data);
    }
    
}
