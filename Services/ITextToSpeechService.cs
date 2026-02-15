namespace ChatLLM.Maui.Services;

public interface ITextToSpeechService
{
    Task SpeakAsync(string text);
    void Stop();
}
