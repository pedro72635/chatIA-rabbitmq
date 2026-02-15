using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChatLLM.Maui.Models;
using ChatLLM.Maui.Services;
using System.Collections.ObjectModel;

namespace ChatLLM.Maui.ViewModels;

public partial class ConfigurationViewModel : ObservableObject
{
    private readonly IRabbitMQService _rabbitMQService;
    private readonly ILMStudioService _lmStudioService;
    private readonly IConfigurationService _configService;

    [ObservableProperty]
    private LLMConfiguration _llmConfig = new();

    [ObservableProperty]
    private RabbitMQConfiguration _rabbitMQConfig = new();

    [ObservableProperty]
    private ObservableCollection<string> _availableModels = new();

    [ObservableProperty]
    private string? _selectedModel;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _connectionStatus = "Desconectado";

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _loadedModelName = "Ninguno";

    // URLs de HuggingFace que LM Studio puede descargar via API
    public List<string> PopularModels { get; } = new()
    {
        "https://huggingface.co/lmstudio-community/Meta-Llama-3.1-8B-Instruct-GGUF",
        "https://huggingface.co/lmstudio-community/Phi-3.5-mini-instruct-GGUF",
        "https://huggingface.co/lmstudio-community/gemma-2-2b-it-GGUF",
        "https://huggingface.co/lmstudio-community/Qwen2.5-7B-Instruct-GGUF",
        "https://huggingface.co/lmstudio-community/Mistral-7B-Instruct-v0.3-GGUF"
    };

    [ObservableProperty]
    private string? _selectedPopularModel;

    public ConfigurationViewModel(
        IRabbitMQService rabbitMQService,
        ILMStudioService lmStudioService,
        IConfigurationService configService)
    {
        _rabbitMQService = rabbitMQService;
        _lmStudioService = lmStudioService;
        _configService = configService;

        LoadConfigurationsAsync();
    }

    private async void LoadConfigurationsAsync()
    {
        LlmConfig = await _configService.LoadLLMConfigAsync();
        RabbitMQConfig = await _configService.LoadRabbitMQConfigAsync();
        await RefreshModelsAsync();
    }

    [RelayCommand]
    private async Task TestRabbitMQConnectionAsync()
    {
        IsConnected = await _rabbitMQService.ConnectAsync(RabbitMQConfig);
        ConnectionStatus = IsConnected ? "✓ Conectado" : "✗ Desconectado";
    }

    [RelayCommand]
    private async Task SaveConfigurationAsync()
    {
        await _configService.SaveLLMConfigAsync(LlmConfig);
        await _configService.SaveRabbitMQConfigAsync(RabbitMQConfig);
        await Application.Current!.MainPage!.DisplayAlert("Éxito", "Configuración guardada correctamente", "OK");
    }

    [RelayCommand]
    private async Task UnloadModelAsync()
    {
        // Prioridad: Usar el InstanceId específico si lo tenemos
        var instanceToUnload = LlmConfig.InstanceId;
        
        // Fallback: Usar el nombre del modelo cargado o seleccionado
        if (string.IsNullOrEmpty(instanceToUnload))
        {
            instanceToUnload = LoadedModelName;
            if (string.IsNullOrEmpty(instanceToUnload) || instanceToUnload == "Ninguno")
            {
                instanceToUnload = SelectedModel ?? LlmConfig.ModelName;
            }
        }

        if (string.IsNullOrEmpty(instanceToUnload) || instanceToUnload == "Ninguno")
        {
            await Application.Current!.MainPage!.DisplayAlert("Aviso", "No hay modelo cargado para descargar.", "OK");
            return;
        }

        var success = await _lmStudioService.UnloadModelAsync(instanceToUnload);
        if (success)
        {
            LoadedModelName = "Ninguno"; // Reset UI
            LlmConfig.InstanceId = null; // Limpiar ID
            await _configService.SaveLLMConfigAsync(LlmConfig); // Guardar estado limpio
            await Application.Current!.MainPage!.DisplayAlert("Éxito", $"Instancia '{instanceToUnload}' descargada.", "OK");
        }
        else
        {
            await Application.Current!.MainPage!.DisplayAlert("Error", "No se pudo descargar el modelo. Verifica los logs.", "OK");
        }
    }

    [RelayCommand]
    private async Task RefreshModelsAsync()
    {
        var models = await _lmStudioService.GetAvailableModelsAsync();
        AvailableModels.Clear();
        foreach (var model in models)
        {
            AvailableModels.Add(model);
        }
    }

    [RelayCommand]
    private async Task LoadModelAsync()
    {
        if (string.IsNullOrEmpty(SelectedModel))
            return;

        // Auto-Unload: Si ya teníamos un modelo cargado en ESTA sesión, lo descargamos primero.
        // Usamos el InstanceId guardado si existe.
        if (!string.IsNullOrEmpty(LlmConfig.InstanceId))
        {
             System.Diagnostics.Debug.WriteLine($"Swapping models: Unloading previous instance '{LlmConfig.InstanceId}'...");
             await _lmStudioService.UnloadModelAsync(LlmConfig.InstanceId);
        }
        else if (!string.IsNullOrEmpty(LoadedModelName) && LoadedModelName != "Ninguno" && LoadedModelName != SelectedModel)
        {
            System.Diagnostics.Debug.WriteLine($"Swapping models: Unloading previous '{LoadedModelName}'...");
            await _lmStudioService.UnloadModelAsync(LoadedModelName);
        }

        // Llamada retorna el ID de la instancia si tiene éxito, o null si falla
        var instanceId = await _lmStudioService.LoadModelAsync(SelectedModel);
        
        if (!string.IsNullOrEmpty(instanceId))
        {
            LlmConfig.ModelName = SelectedModel;
            LlmConfig.InstanceId = instanceId; // Guardamos el ID específico
            LoadedModelName = SelectedModel;
            
            // Guardar configuración automáticamente para que App.xaml.cs sepa qué modelo descargar al salir
            await _configService.SaveLLMConfigAsync(LlmConfig);
            await Application.Current!.MainPage!.DisplayAlert("Éxito", $"Modelo cargado: {SelectedModel}\nID Instancia: {instanceId}", "OK");
        }
        else
        {
            await Application.Current!.MainPage!.DisplayAlert("Error", $"No se pudo cargar '{SelectedModel}'.\n\nVerifica LM Studio.", "OK");
        }
    }

    [RelayCommand]
    private async Task DownloadModelAsync()
    {
        if (string.IsNullOrEmpty(SelectedPopularModel))
            return;

        IsDownloading = true;
        DownloadProgress = 0;

        var progress = new Progress<double>(p => DownloadProgress = p);
        var success = await _lmStudioService.DownloadModelAsync(SelectedPopularModel, progress);

        IsDownloading = false;

        if (success)
        {
            await Application.Current!.MainPage!.DisplayAlert("Éxito", "Descarga iniciada en LM Studio.\n\nPuede tardar varios minutos dependiendo del tamaño del modelo.", "OK");
            await RefreshModelsAsync();
        }
        else
        {
            await Application.Current!.MainPage!.DisplayAlert("Error", 
                "No se pudo iniciar la descarga.\n\n" +
                "Verifica que:\n" +
                "1. LM Studio está corriendo\n" +
                "2. El servidor API está activo\n" +
                "3. Tienes conexión a internet", "OK");
        }
    }
}
