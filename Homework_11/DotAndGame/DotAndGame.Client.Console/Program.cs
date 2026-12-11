using System.Net.Sockets;
using System.Text;
using DotAndGame.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
Console.Write("Введите имя: ");
string? name = Console.ReadLine()?.Trim();
if (string.IsNullOrWhiteSpace(name))
{
    Console.Error.WriteLine("Имя не может быть пустым.");
    return 1;
}

using var chat = new TcpChatClient();
try
{
    await chat.ConnectAsync("127.0.0.1", 8888, name);
    Console.WriteLine("Введите сообщение или /exit для выхода.");
    Task receive = ReceiveAsync();
    Task send = Task.Run(SendAsync);
    await await Task.WhenAny(receive, send);
    return 0;
}
catch (Exception ex) when (ex is IOException or SocketException)
{
    Console.Error.WriteLine($"Ошибка соединения: {ex.Message}");
    return 1;
}

async Task ReceiveAsync()
{
    while (await chat.ReadMessageAsync() is { } message)
    {
        Console.WriteLine(message);
    }

    Console.WriteLine("Соединение с сервером закрыто.");
}

async Task SendAsync()
{
    while (Console.ReadLine() is { } line)
    {
        string message = line.Trim();
        if (message == "/exit")
        {
            return;
        }

        if (message.Length > 0)
        {
            await chat.SendMessageAsync(message);
        }
    }
}
