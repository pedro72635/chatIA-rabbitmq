using ChatLLM.Maui.Services;

namespace ChatLLM.Maui;

public partial class App : Application
{
    private readonly ILMStudioService _lmStudioService;
    private readonly IConfigurationService _configService;

    public App(ILMStudioService lmStudioService, IConfigurationService configService)
    {
        InitializeComponent();
        _lmStudioService = lmStudioService;
        _configService = configService;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());
        
        // Descargar modelo cuando se cierre la ventana
        window.Destroying += async (s, e) =>
        {
            try
            {
                var config = await _configService.LoadLLMConfigAsync();
                
                // Priorizar InstanceId para descargar EXACTAMENTE lo que cargamos
                var instanceToUnload = config.InstanceId;
                if (string.IsNullOrEmpty(instanceToUnload))
                {
                    instanceToUnload = config.ModelName;
                }

                if (!string.IsNullOrEmpty(instanceToUnload))
                {
                    System.Diagnostics.Debug.WriteLine($"Aplicación cerrándose - Descargando instancia {instanceToUnload}...");
                    await _lmStudioService.UnloadModelAsync(instanceToUnload);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al descargar modelo al cerrar: {ex.Message}");
            }
        };
        
        return window;
    }
}