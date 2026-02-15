using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChatLLM.Maui.Models;
using ChatLLM.Maui.Services;
using System.Collections.ObjectModel;
using Newtonsoft.Json;

namespace ChatLLM.Maui.ViewModels;

public partial class ChatViewModel : ObservableObject
{
    private readonly IRabbitMQService _rabbitMQService;
    private readonly ILMStudioService _lmStudioService;
    private readonly IConfigurationService _configService;
    private readonly ITextToSpeechService _ttsService;
    private readonly string _instanceId = Guid.NewGuid().ToString();

    [ObservableProperty]
    private ObservableCollection<ChatMessage> _messages = new();



    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private bool _isTTSEnabled;

    [ObservableProperty]
    private string _startButtonText = "Iniciar";

    [ObservableProperty]
    private bool _shouldInitiateConversation;

    private LLMConfiguration? _llmConfig;
    private RabbitMQConfiguration? _rabbitConfig;

    public ChatViewModel(
        IRabbitMQService rabbitMQService,
        ILMStudioService lmStudioService,
        IConfigurationService configService,
        ITextToSpeechService ttsService)
    {
        _rabbitMQService = rabbitMQService;
        _lmStudioService = lmStudioService;
        _configService = configService;
        _ttsService = ttsService;

        _rabbitMQService.MessageReceived += OnMessageReceived;
        LoadConfigurationsAsync();
    }

    private async void LoadConfigurationsAsync()
    {
        _llmConfig = await _configService.LoadLLMConfigAsync();
        _rabbitConfig = await _configService.LoadRabbitMQConfigAsync();
    }

    [RelayCommand]
    private async Task ToggleChatAsync()
    {
        if (IsRunning)
        {
            await StopChatAsync();
        }
        else
        {
            await StartChatAsync();
        }
    }

    private async Task StartChatAsync()
    {
        // RECARGAR CONFIGURACIÓN SIEMPRE AL INICIAR
        // Esto asegura que los cambios en System Prompt se apliquen inmediatamente
        _llmConfig = await _configService.LoadLLMConfigAsync();
        _rabbitConfig = await _configService.LoadRabbitMQConfigAsync();

        if (_llmConfig == null || _rabbitConfig == null)
        {
            await Application.Current!.MainPage!.DisplayAlert("Error", "Configura primero LLM y RabbitMQ", "OK");
            return;
        }

        if (string.IsNullOrEmpty(_llmConfig.ModelName))
        {
            await Application.Current!.MainPage!.DisplayAlert("Error", "Carga un modelo LLM primero", "OK");
            return;
        }

        // Conectar a RabbitMQ si no está conectado
        if (!_rabbitMQService.IsConnected)
        {
            var connected = await _rabbitMQService.ConnectAsync(_rabbitConfig);
            if (!connected)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "No se pudo conectar a RabbitMQ", "OK");
                return;
            }
        }

        // Iniciar escucha de mensajes
        await _rabbitMQService.StartListeningAsync(_rabbitConfig.MyQueue);

        IsRunning = true;
        StartButtonText = "Detener";

        // Si esta instancia debe iniciar la conversación, generar mensaje inicial
        if (ShouldInitiateConversation)
        {
            await Task.Delay(1000); // Esperar un momento para que todo esté listo
            await GenerateInitialMessageAsync();
        }
    }

    private Task StopChatAsync()
    {
        IsRunning = false;
        StartButtonText = "Iniciar";
        return Task.CompletedTask;
    }

    private async Task GenerateInitialMessageAsync()
    {
        if (_llmConfig == null || _rabbitConfig == null)
            return;

        try
        {
            var prompt = GenerateNextMessagePrompt(true);
            var response = await _lmStudioService.GenerateResponseAsync(prompt, new List<ChatMessage>(), _llmConfig);

            // 1. Mostrar localmente primero (Optimistic UI)
            var localMessage = new ChatMessage
            {
                Content = response,
                Sender = _instanceId,
                IsLocalMessage = true,
                Timestamp = DateTime.Now
            };

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Messages.Add(localMessage);
                System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] Mensaje inicial mostrado localmente.");
            });

            // 2. Enviar al Exchange
            var envelope = new MessageEnvelope
            {
                SenderId = _instanceId,
                Content = response,
                Timestamp = DateTime.Now,
                MessageType = "initial"
            };

            var json = JsonConvert.SerializeObject(envelope);
            await _rabbitMQService.SendMessageAsync(json, _rabbitConfig.MyQueue);
            
            System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] Mensaje inicial enviado al exchange.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error generando mensaje inicial: {ex.Message}");
        }
    }

    private async Task GenerateAndSendResponseAsync()
    {
        if (_llmConfig == null || _rabbitConfig == null || !IsRunning)
            return;

        try
        {
            // Esperar un momento (simular "pensando")
            await Task.Delay(2000);

            var prompt = GenerateNextMessagePrompt(false);
            
            // IMPORTANTE: Pasamos una lista vacía de historial porque el prompt ya contiene 
            // el contexto necesario (el último mensaje del oponente).
            // Esto evita duplicar información y reduce la repetición.
            var response = await _lmStudioService.GenerateResponseAsync(prompt, new List<ChatMessage>(), _llmConfig);

            // 1. Mostrar localmente primero (Optimistic UI)
            var localMessage = new ChatMessage
            {
                Content = response,
                Sender = _instanceId,
                IsLocalMessage = true,
                Timestamp = DateTime.Now
            };

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Messages.Add(localMessage);
                System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] Respuesta mostrada localmente.");
            });

            // 2. Enviar al Exchange
            var envelope = new MessageEnvelope
            {
                SenderId = _instanceId,
                Content = response,
                Timestamp = DateTime.Now,
                MessageType = "response"
            };

            var json = JsonConvert.SerializeObject(envelope);
            await _rabbitMQService.SendMessageAsync(json, _rabbitConfig.MyQueue);
            
            System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] Respuesta enviada al exchange.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error generando respuesta: {ex.Message}");
        }
    }

    private void OnMessageReceived(object? sender, string messageJson)
    {
        try
        {
            var envelope = JsonConvert.DeserializeObject<MessageEnvelope>(messageJson);
            if (envelope == null) return;

            // IGNORAR PROPIOS MENSAJES (ya se mostraron localmente)
            if (envelope.SenderId == _instanceId)
            {
                return;
            }

            System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] Mensaje remoto recibido de {envelope.SenderId.Substring(0, 8)}");

            // Crear mensaje para la UI
            var chatMessage = new ChatMessage
            {
                Content = envelope.Content,
                Sender = envelope.SenderId,
                IsLocalMessage = false, // Es remoto
                Timestamp = envelope.Timestamp
            };

            // Agregar a la UI
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Messages.Add(chatMessage);
            });

            // TTS si está activado
            if (IsTTSEnabled)
            {
                Task.Run(async () => await _ttsService.SpeakAsync(envelope.Content));
            }

            // Generar respuesta si estamos corriendo
            if (IsRunning)
            {
                Task.Run(async () => await GenerateAndSendResponseAsync());
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[{_instanceId.Substring(0, 8)}] ERROR procesando mensaje: {ex.Message}");
        }
    }

    private string GenerateNextMessagePrompt(bool isInitial)
    {
        if (isInitial)
        {
            // Solo pedimos iniciar. El Rol y Tema deben estar en el System Prompt.
            // Mantenemos la instrucción de Castellano para consistencia.
            return "Inicia la conversación basándote en tu System Prompt. Sé breve. Responde siempre en CASTELLANO.";
        }
        else
        {
            // Tomamos solo el ÚLTIMO mensaje (el del interlocutor)
            var lastMessage = Messages.LastOrDefault();
            var context = lastMessage != null ? $"- {lastMessage.Content}" : "Sin contexto previo.";

            // Prompt genérico que fuerza a seguir el rol definido en System Prompt
            return $@"El otro usuario dijo:
            {context}

            Responde a esto manteniendo tu rol/personaje.
            Sé directo.
            Responde siempre en CASTELLANO.";
        }
    }

    [RelayCommand]
    private void ToggleTTS()
    {
        IsTTSEnabled = !IsTTSEnabled;
        
        if (!IsTTSEnabled)
        {
            // Si se desactiva, detener la voz inmediatamente
            _ttsService.Stop();
        }
    }

    [RelayCommand]
    private async Task ClearMessagesAsync()
    {
        Messages.Clear();
        
        // También limpiamos la cola RabbitMQ para evitar procesar mensajes antiguos
        if (_rabbitConfig != null && _rabbitMQService.IsConnected)
        {
            await _rabbitMQService.PurgeQueueAsync(_rabbitConfig.MyQueue);
        }
    }
}
