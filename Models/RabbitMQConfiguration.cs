namespace ChatLLM.Maui.Models;

public class RabbitMQConfiguration
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string MyQueue { get; set; } = "my_queue";
    
    // Exchange configuration
    public string ExchangeName { get; set; } = "chat.debate";
    public string ExchangeType { get; set; } = "fanout";
    public string RoutingKey { get; set; } = "debate.message";
}
