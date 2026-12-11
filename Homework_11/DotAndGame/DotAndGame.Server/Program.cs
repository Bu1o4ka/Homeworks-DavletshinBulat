using System.Net.Sockets;
using System.Text;
using DotAndGame.Server;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    shutdown.Cancel();
};

try
{
    await new ChatServer(8888).RunAsync(shutdown.Token);
}
catch (SocketException ex)
{
    Console.Error.WriteLine($"Ошибка сервера: {ex.Message}");
    return 1;
}

return 0;
