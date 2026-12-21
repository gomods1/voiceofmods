using System;
using Il2CppUIFramework;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>The game's text box (the hero's name): says that it opened and what it holds, then each change.</summary>
internal static class NameEntryWatcher
{
    private static string? _text; // null while closed
    private static int _open; // frames in a row
    private static string _lastError = "";
    public static bool IsOpen => _text != null;

    public static void Update()
    {
        try
        {
            var m = InputTextManager.Instance(); var t = ModEntry.Text;
            if (m?.inputPlatform == null || !m.IsInput()) { _text = null; _open = 0; return; }
            if (++_open < 10) return; // while the game starts this is true for an instant, with no box on screen
            var now = TextCleaner.Clean(m.GetInputText() ?? "");
            if (_text == null) ModEntry.Speech.Say(t.Get(now.Length > 0 ? "name.open" : "name.open_empty", "text", now));
            else if (now != _text)
            {
                var typed = now.Length == _text.Length + 1 && now.StartsWith(_text, StringComparison.Ordinal); var cut = now.Length < _text.Length && _text.StartsWith(now, StringComparison.Ordinal);
                ModEntry.Speech.Say(typed ? now[^1..] : cut ? t.Get("name.deleted", "text", _text[now.Length..]) : now.Length > 0 ? now : t.Get("name.empty"));
            }
            _text = now;
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Name entry: " + e); _lastError = e.Message; }
    }
}
