namespace ChatLLM.Maui.Models;

public class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Content { get; set; } = string.Empty;
    public string Sender { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool IsLocalMessage { get; set; }
    public string DisplayTime => Timestamp.ToString("HH:mm");
}
