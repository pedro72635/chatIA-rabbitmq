using ChatLLM.Maui.Models;

namespace ChatLLM.Maui.Services;

public interface IRabbitMQService
{
    Task<bool> ConnectAsync(RabbitMQConfiguration config);
    Task SendMessageAsync(string message, string queue);
    Task PurgeQueueAsync(string queue);
    event EventHandler<string>? MessageReceived;
    Task StartListeningAsync(string queue);
    Task DisconnectAsync();
    bool IsConnected { get; }
}
