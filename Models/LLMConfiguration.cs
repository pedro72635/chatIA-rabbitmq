namespace ChatLLM.Maui.Models;

public class LLMConfiguration
{
    public string ModelName { get; set; } = "";
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 500;
    public string SystemPrompt { get; set; } = "Eres un asistente útil.";
    public string ApiUrl { get; set; } = "http://localhost:1234";
    public string? InstanceId { get; set; } // ID específico de la instancia cargada en LM Studio
}
