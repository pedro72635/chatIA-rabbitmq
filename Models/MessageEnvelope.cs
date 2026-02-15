namespace ChatLLM.Maui.Models;

public class MessageEnvelope
{
    public string SenderId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string MessageType { get; set; } = "response"; // "initial", "response", "turn"
}
