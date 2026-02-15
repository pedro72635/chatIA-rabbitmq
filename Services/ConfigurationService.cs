using ChatLLM.Maui.Models;
using Newtonsoft.Json;

namespace ChatLLM.Maui.Services;

public class ConfigurationService : IConfigurationService
{
    private const string LLMConfigKey = "llm_config";
    private const string RabbitMQConfigKey = "rabbitmq_config";

    public Task SaveLLMConfigAsync(LLMConfiguration config)
    {
        var json = JsonConvert.SerializeObject(config);
        Preferences.Set(LLMConfigKey, json);
        return Task.CompletedTask;
    }

    public Task<LLMConfiguration> LoadLLMConfigAsync()
    {
        var json = Preferences.Get(LLMConfigKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return Task.FromResult(new LLMConfiguration());

        var config = JsonConvert.DeserializeObject<LLMConfiguration>(json);
        return Task.FromResult(config ?? new LLMConfiguration());
    }

    public Task SaveRabbitMQConfigAsync(RabbitMQConfiguration config)
    {
        var json = JsonConvert.SerializeObject(config);
        Preferences.Set(RabbitMQConfigKey, json);
        return Task.CompletedTask;
    }

    public Task<RabbitMQConfiguration> LoadRabbitMQConfigAsync()
    {
        var json = Preferences.Get(RabbitMQConfigKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return Task.FromResult(new RabbitMQConfiguration());

        var config = JsonConvert.DeserializeObject<RabbitMQConfiguration>(json);
        return Task.FromResult(config ?? new RabbitMQConfiguration());
    }
}
