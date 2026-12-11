using System.Collections.ObjectModel;
using System.Net.Sockets;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly ObservableCollection<string> _messages = new();
    private TcpChatClient? _client;

    public MainPage()
    {
        InitializeComponent();
        MessagesCollectionView.ItemsSource = _messages;
        Unloaded += (_, _) => _client?.Dispose();
    }

    private async void ConnectButton_Clicked(object? sender, EventArgs e)
    {
        if (_client is not null)
        {
            return;
        }

        string? name = UserNameEntry.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            ConnectionStatusLabel.Text = "Введите имя пользователя.";
            UserNameEntry.Focus();
            return;
        }

        var client = new TcpChatClient();
        _client = client;
        ConnectButton.IsEnabled = false;
        ConnectionStatusLabel.Text = "Подключение…";

        try
        {
            string host = DeviceInfo.Platform == DevicePlatform.Android ? "10.0.2.2" : "127.0.0.1";
            await client.ConnectAsync(host, 8888, name);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or ArgumentException)
        {
            EndChat(client, $"Не удалось подключиться. {ex.Message}");
            return;
        }

        _messages.Clear();
        MessageEntry.Text = string.Empty;
        UserNameLabel.Text = $"Пользователь: {name}";
        LoginLayout.IsVisible = false;
        ChatLayout.IsVisible = true;
        await ReceiveMessagesAsync(client);
    }

    private async Task ReceiveMessagesAsync(TcpChatClient client)
    {
        try
        {
            while (await client.ReadMessageAsync() is { } message && _client == client)
            {
                _messages.Add(message);
                MessagesCollectionView.ScrollTo(_messages.Count - 1, position: ScrollToPosition.End, animate: false);
            }

            EndChat(client, "Соединение с сервером закрыто.");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            EndChat(client, "Соединение с сервером прервано.");
        }
    }

    private async void SendButton_Clicked(object? sender, EventArgs e)
    {
        string? message = MessageEntry.Text?.Trim();
        if (_client is not { } client || !ChatLayout.IsVisible || !SendButton.IsEnabled ||
            string.IsNullOrEmpty(message))
        {
            return;
        }

        SendButton.IsEnabled = false;
        MessageEntry.IsEnabled = false;
        try
        {
            await client.SendMessageAsync(message);
            if (_client == client)
            {
                MessageEntry.Text = string.Empty;
            }
        }
        catch (ArgumentException ex)
        {
            await DisplayAlertAsync("Ошибка отправки", ex.Message, "ОК");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            EndChat(client, "Не удалось отправить сообщение. Соединение прервано.");
        }
        finally
        {
            if (_client == client)
            {
                SendButton.IsEnabled = true;
                MessageEntry.IsEnabled = true;
                MessageEntry.Focus();
            }
        }
    }

    private void DisconnectButton_Clicked(object? sender, EventArgs e)
    {
        if (_client is { } client)
        {
            EndChat(client, "Вы отключились от сервера.");
        }
    }

    private void EndChat(TcpChatClient client, string status)
    {
        if (_client != client)
        {
            return;
        }

        _client = null;
        client.Dispose();
        ChatLayout.IsVisible = false;
        LoginLayout.IsVisible = true;
        ConnectButton.IsEnabled = true;
        SendButton.IsEnabled = true;
        MessageEntry.IsEnabled = true;
        ConnectionStatusLabel.Text = status;
    }
}
