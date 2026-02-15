namespace ChatLLM.Maui.Services;

public class TextToSpeechService : ITextToSpeechService
{
    private CancellationTokenSource? _cts;

    public async Task SpeakAsync(string text)
    {
        // Cancelar cualquier discurso anterior
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        try
        {
            await Microsoft.Maui.Media.TextToSpeech.Default.SpeakAsync(text, cancelToken: _cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Ignorar cancelación intencional
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error en TTS: {ex.Message}");
        }
    }

    public void Stop()
    {
        if (_cts != null && !_cts.IsCancellationRequested)
        {
            _cts.Cancel();
        }
    }
}
