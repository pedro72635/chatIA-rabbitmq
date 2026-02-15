using Microsoft.Extensions.Logging;
using ChatLLM.Maui.Services;
using ChatLLM.Maui.ViewModels;
using ChatLLM.Maui.Views;

namespace ChatLLM.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                // Fuente personalizada para estilo Stardew Valley
                fonts.AddFont("Stardew_Valley.ttf", "StardewFont");
            });

        // Registrar servicios
        // IMPORTANTE: Transient para que cada instancia tenga su propia conexión RabbitMQ
        builder.Services.AddTransient<IRabbitMQService, RabbitMQService>();
        builder.Services.AddSingleton<ILMStudioService, LMStudioService>();
        builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
        builder.Services.AddSingleton<ITextToSpeechService, TextToSpeechService>();

        // Registrar ViewModels
        builder.Services.AddTransient<ConfigurationViewModel>();
        builder.Services.AddTransient<ChatViewModel>();

        // Registrar Views
        builder.Services.AddTransient<ChatPage>();
        builder.Services.AddTransient<ConfigurationPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
