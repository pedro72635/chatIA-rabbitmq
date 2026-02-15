using ChatLLM.Maui.Models;
using Newtonsoft.Json;
using System.Text;

namespace ChatLLM.Maui.Services;

public class LMStudioService : ILMStudioService
{
    private readonly HttpClient _httpClient;

    public LMStudioService()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(2);
    }

    public async Task<List<string>> GetAvailableModelsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("http://localhost:1234/v1/models");
            if (!response.IsSuccessStatusCode)
                return new List<string>();

            var content = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<ModelsResponse>(content);
            
            return result?.Data?.Select(m => m.Id).ToList() ?? new List<string>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error obteniendo modelos: {ex.Message}");
            return new List<string>();
        }
    }

    public async Task<string?> LoadModelAsync(string modelName)
    {
        try
        {
            // LM Studio usa /api/v1/models/load para cargar modelos
            var requestData = new
            {
                model = modelName
            };

            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("http://localhost:1234/api/v1/models/load", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Modelo cargado. Respuesta: {responseBody}");
                
                // Intentar extraer el ID de la instancia
                try 
                {

                    var result = JsonConvert.DeserializeObject<dynamic>(responseBody);
                    
                    // IMPORTANTE: LM Studio devuelve 'model_instance_id' para instancias (con :2 etc)
                    // 'id' suele ser el nombre base del modelo.
                    string instanceId = result?.model_instance_id ?? result?.id;
                    
                    if (!string.IsNullOrEmpty(instanceId))
                    {
                        System.Diagnostics.Debug.WriteLine($"✅ ID de Instancia detectado: {instanceId}");
                        return instanceId; 
                    }
                }
                catch 
                { 
                    // Si falla el parseo, devolvemos el nombre original como fallback
                }
                
                return modelName; 
            }
            
            var errorContent = await response.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"Error cargando modelo: {errorContent}");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando modelo: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> UnloadModelAsync(string instanceId)
    {
        try
        {
            // ESTRATEGIA: Intentar descarga GRANULAR usando CLI 'lms' primero
            // Porque /api/v0/unload descarga TODOS los modelos, y /api/v1/models/unload da 404.
            
            System.Diagnostics.Debug.WriteLine($"Intentando descargar modelo específico '{instanceId}' usando CLI lms...");
            
            var processStartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "lms",
                Arguments = $"unload \"{instanceId}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var process = System.Diagnostics.Process.Start(processStartInfo))
            {
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    if (process.ExitCode == 0)
                    {
                         System.Diagnostics.Debug.WriteLine($"✅ Modelo {instanceId} descargado vía CLI.");
                         return true;
                    }
                    else
                    {
                        var error = await process.StandardError.ReadToEndAsync();
                        System.Diagnostics.Debug.WriteLine($"⚠️ CLI falló: {error}. Intentando API...");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"⚠️ Error ejecutando CLI: {ex.Message}. Intentando API...");
        }

        // FALLBACK: Usar API (Nota: Esto podría cerrar todos los modelos si usa /api/v0/unload)
        try 
        {
             // Intentamos primero el endpoint específico v1 por si acaso se arregló
             var content = new StringContent(JsonConvert.SerializeObject(new { instance_id = instanceId }), Encoding.UTF8, "application/json");
             // var responseV1 = await _httpClient.PostAsync("http://localhost:1234/api/v1/model/unload", content); // Comentado por fallo

             // Usamos el que sabemos que funciona (aunque sea radical)
             var response = await _httpClient.PostAsync("http://localhost:1234/api/v0/unload", content);
             return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
             System.Diagnostics.Debug.WriteLine($"❌ Error fatal descargando modelo: {ex.Message}");
             return false;
        }
    }

    public async Task<string> GenerateResponseAsync(string prompt, List<ChatMessage> history, LLMConfiguration config)
    {
        try
        {
            var messages = new List<object>
            {
                new { role = "system", content = config.SystemPrompt }
            };

            // Agregar historial (últimos 5 mensajes para contexto)
            foreach (var msg in history.TakeLast(5))
            {
                messages.Add(new
                {
                    role = msg.IsLocalMessage ? "assistant" : "user",
                    content = msg.Content
                });
            }

            // Agregar el prompt actual
            messages.Add(new { role = "user", content = prompt });

            var requestData = new
            {
                model = config.ModelName,
                messages = messages,
                temperature = config.Temperature,
                max_tokens = config.MaxTokens
            };

            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync($"{config.ApiUrl}/v1/chat/completions", content);
            
            if (!response.IsSuccessStatusCode)
                return "Error: No se pudo generar respuesta";

            var responseBody = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<ChatCompletionResponse>(responseBody);
            
            return result?.Choices?.FirstOrDefault()?.Message?.Content ?? "Sin respuesta";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error generando respuesta: {ex.Message}");
            return $"Error: {ex.Message}";
        }
    }

    public async Task<bool> DownloadModelAsync(string modelId, IProgress<double>? progress = null)
    {
        try
        {
            // LM Studio usa /api/v1/models/download (no /v1/models/download)
            var requestData = new
            {
                model = modelId
            };

            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("http://localhost:1234/api/v1/models/download", content);
            
            if (response.IsSuccessStatusCode)
            {
                progress?.Report(100);
                return true;
            }
            
            var errorContent = await response.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"Error descargando modelo: {errorContent}");
            progress?.Report(0);
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error descargando modelo: {ex.Message}");
            progress?.Report(0);
            return false;
        }
    }

    // Clases de respuesta
    private class ModelsResponse
    {
        [JsonProperty("data")]
        public List<ModelData>? Data { get; set; }
    }

    private class ModelData
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
    }

    private class ChatCompletionResponse
    {
        [JsonProperty("choices")]
        public List<Choice>? Choices { get; set; }
    }

    private class Choice
    {
        [JsonProperty("message")]
        public Message? Message { get; set; }
    }

    private class Message
    {
        [JsonProperty("content")]
        public string Content { get; set; } = string.Empty;
    }
}
