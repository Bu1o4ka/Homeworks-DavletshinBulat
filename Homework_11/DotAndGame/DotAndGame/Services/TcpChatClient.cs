using System.Net.Sockets;

namespace DotAndGame.Services;

public sealed class TcpChatClient : IDisposable
{
    private readonly TcpClient _socket = new();
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public async Task ConnectAsync(string host, int port, string name)
    {
        await _socket.ConnectAsync(host, port).ConfigureAwait(false);
        NetworkStream stream = _socket.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
        await SendMessageAsync(name).ConfigureAwait(false);
    }

    public Task<string?> ReadMessageAsync()
    {
        StreamReader reader = _reader ?? throw new InvalidOperationException("Сначала подключитесь к серверу.");
        return reader.ReadLineAsync();
    }

    public Task SendMessageAsync(string message)
    {
        if (message.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            throw new ArgumentException("Сообщение должно занимать одну строку.", nameof(message));
        }

        StreamWriter writer = _writer ?? throw new InvalidOperationException("Сначала подключитесь к серверу.");
        return writer.WriteLineAsync(message);
    }

    public void Dispose() => _socket.Dispose();
}
