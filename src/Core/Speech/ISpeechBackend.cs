namespace VoiceOfCards.Core.Speech;

public interface ISpeechBackend
{
    string Name { get; }
    /// <summary>Queues the text. Returns null on success, else a readable error.</summary>
    string? Output(string text);
    /// <summary>Drops the current voice and looks for the best one again (screen reader restarted).</summary>
    bool Reconnect();
    void Shutdown();
}
