using System;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Core.Speech;

/// <summary>The only way the mod speaks. Always queues, never interrupts. Main thread only.</summary>
public sealed class SpeechOutput
{
    private static readonly TimeSpan RetryEvery = TimeSpan.FromSeconds(3);
    private readonly ISpeechBackend? _backend;
    private readonly BufferManager _buffers;
    private readonly Func<DateTime> _now;
    private DateTime _lastRetry = DateTime.MinValue;
    public string LastSpoken { get; private set; } = "";
    /// <summary>How many lines have been said: tells whether a key was answered.</summary>
    public int Count { get; private set; }
    /// <summary>Every line handed to the voice, for the log and the test harness.</summary>
    public event Action<string>? Spoken;
    /// <summary>Every line left to the game's own voice.</summary>
    public event Action<string>? Voiced;

    public SpeechOutput(ISpeechBackend? backend, BufferManager buffers, Func<DateTime>? now = null)
    { _backend = backend; _buffers = buffers; _now = now ?? (() => DateTime.UtcNow); }

    /// <summary>Focus echoes and answers to a key: not recorded as events.</summary>
    public void Say(string? text)
    {
        var t = TextCleaner.Clean(text);
        if (t.Length == 0) return;
        LastSpoken = t; Count++;
        Spoken?.Invoke(t);
        if (_backend == null) return;
        var error = _backend.Output(t);
        if (error == null) return;
        if (_now() - _lastRetry < RetryEvery) return;
        _lastRetry = _now();
        Log.Warn($"Speech failed ({error}), reconnecting");
        if (_backend.Reconnect() && _backend.Output(t) is { } again) Log.Warn($"Speech still failing: {again}");
    }

    /// <summary>A line the game's own voice says at this moment: kept and repeated like any other, but not said twice.</summary>
    public void LeaveToVoice(string? text)
    {
        var t = TextCleaner.Clean(text);
        if (t.Length == 0) return;
        _buffers.Events.Add(t); LastSpoken = t; Count++;
        Voiced?.Invoke(t);
    }

    /// <summary>Things that happen on their own (story, results, notices): also kept in the Events buffer.</summary>
    public void SayEvent(string? text)
    {
        var t = TextCleaner.Clean(text);
        if (t.Length == 0) return;
        _buffers.Events.Add(t);
        Say(t);
    }
}
