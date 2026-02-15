using ChatLLM.Maui.Models;

namespace ChatLLM.Maui.Services;

public interface ILMStudioService
{
    Task<List<string>> GetAvailableModelsAsync();
    Task<string?> LoadModelAsync(string modelName);
    Task<bool> UnloadModelAsync(string instanceId);
    Task<string> GenerateResponseAsync(string prompt, List<ChatMessage> history, LLMConfiguration config);
    Task<bool> DownloadModelAsync(string modelId, IProgress<double>? progress = null);
}
