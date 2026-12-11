using System.Net.Sockets;

namespace DotAndGame.Server;

internal sealed class ClientConnection(TcpClient socket)
{
    private readonly SemaphoreSlim _writeLock = new(1);
    private readonly StreamWriter _writer = new(socket.GetStream()) { AutoFlush = true };

    public async Task RunAsync(ChatServer server, CancellationToken cancellationToken)
    {
        string? name = null;
        try
        {
            using var reader = new StreamReader(socket.GetStream(), leaveOpen: true);
            name = (await reader.ReadLineAsync(cancellationToken))?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            server.Add(this);
            await server.BroadcastAsync($"{name} вошёл в чат", cancellationToken);

            while (await reader.ReadLineAsync(cancellationToken) is { } message)
            {
                if (!string.IsNullOrWhiteSpace(message))
                {
                    await server.BroadcastAsync($"{name}: {message}", cancellationToken);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            Console.Error.WriteLine($"Соединение завершено: {ex.Message}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            bool wasConnected = server.Remove(this);
            Close();
            if (wasConnected && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await server.BroadcastAsync($"{name} вышел из чата", cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                }
            }
        }
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await _writer.WriteLineAsync(message.AsMemory(), cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            Close();
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Close() => socket.Dispose();
}
