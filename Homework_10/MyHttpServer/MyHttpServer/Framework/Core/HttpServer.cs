using System.Net;
using System.Text;
using System.Text.Json;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Services.Authentication;


namespace MyHttpServer;

public class HttpServer
{
    private readonly HttpListener server = new HttpListener();
    private readonly Handler _requestHandler = new StaticFileHandler
    {
        Successor = new ControllerHandler(new UserSessionService())
    };
    public Task Start()
    {
        string settingsPath = File.Exists("settings.json")
            ? "settings.json"
            : Path.Combine(AppContext.BaseDirectory, "settings.json");
        var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(settingsPath)) ?? new Settings();
        return Start(settings.Server);
    }

    internal async Task Start(Server settings)
    {
        string uniPrefix = $"http://{settings.Host}:{settings.Port}/";
        if (!string.IsNullOrEmpty(settings.Path))
        {
            uniPrefix += $"{settings.Path}/";
        }
        server.Prefixes.Add(uniPrefix);
        server.Start();
        Console.WriteLine("Сервер работает и слушает: " + uniPrefix);
        while (server.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await server.GetContextAsync();
            }
            catch (HttpListenerException) when (!server.IsListening)
            {
                break;
            }
            await ProcessRequestAsync(context);
        }
    }
    public void Stop()
    {
        server.Stop();
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        Console.WriteLine("Пришел запрос");
        await _requestHandler.HandleRequest(context);
        Console.WriteLine($"Обработан запрос: {context.Request.Url}");
    }
}
