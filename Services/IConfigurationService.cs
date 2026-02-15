using ChatLLM.Maui.Models;

namespace ChatLLM.Maui.Services;

public interface IConfigurationService
{
    Task SaveLLMConfigAsync(LLMConfiguration config);
    Task<LLMConfiguration> LoadLLMConfigAsync();
    Task SaveRabbitMQConfigAsync(RabbitMQConfiguration config);
    Task<RabbitMQConfiguration> LoadRabbitMQConfigAsync();
}
