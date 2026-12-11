using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

internal sealed class ChatServer(int port)
{
    private readonly ConcurrentDictionary<ClientConnection, byte> _clients = new();

    public async Task RunAsync(CancellationToken shutdownToken)
    {
        using var shutdown = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken);
        CancellationToken cancellationToken = shutdown.Token;
        var listener = new TcpListener(IPAddress.Any, port);
        var handlers = new HashSet<Task>();
        listener.Start();
        Console.WriteLine($"Сервер слушает TCP-порт {port}. Для остановки нажмите Ctrl+C.");

        try
        {
            while (true)
            {
                TcpClient socket = await listener.AcceptTcpClientAsync(cancellationToken);
                handlers.RemoveWhere(task => task.IsCompletedSuccessfully);
                handlers.Add(new ClientConnection(socket).RunAsync(this, cancellationToken));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Stop();
            await shutdown.CancelAsync();
            await Task.WhenAll(handlers);
        }
    }

    public void Add(ClientConnection client) => _clients.TryAdd(client, 0);

    public bool Remove(ClientConnection client) => _clients.TryRemove(client, out _);

    public async Task BroadcastAsync(string message, CancellationToken cancellationToken)
    {
        Console.WriteLine(message);
        await Task.WhenAll(_clients.Keys.Select(client => client.SendAsync(message, cancellationToken)));
    }
}
