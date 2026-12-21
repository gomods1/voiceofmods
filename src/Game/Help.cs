using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
namespace VoiceOfCards.Game;

/// <summary>F1: the keys that work here, one line at a time. First what the game itself shows at the edge of the screen, then what the
/// mod adds. While the list is open the game sees no keys.</summary>
internal static class Help
{
    private static List<string>? _lines; private static int _at; private static bool _untilReleased;
    private static readonly KeyCode[] Closing = { KeyCode.F1, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Escape, KeyCode.Backspace };
    public static bool IsOpen => _lines != null;
    public static bool ClaimsKeys { get { if (_untilReleased && !Pad.Closing && !Closing.Any(k => Application.isFocused && Input.GetKey(k))) _untilReleased = false; return IsOpen || _untilReleased; } }

    /// <summary>What the player is doing: modes first, then the screen in front.</summary>
    public static string Context => MapCursor.IsOpen ? "cursor" : NameEntryWatcher.IsOpen ? "name" : MovieWatcher.IsPlaying ? "movie"
        : ModEntry.Router.Current switch { "none" or "objective" => "story", "option" or "save" or "item" or "shop" or "dialog" => "menu", var s => s };

    public static void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1) || Pad.Down(Pad.Key.LT)) { Do(IsOpen ? "close" : "open"); return; }
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Pad.Down(Pad.Key.Down)) Do("next"); else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Pad.Down(Pad.Key.Up)) Do("previous");
        else if (Closing.Any(Input.GetKeyDown) || Pad.Down(Pad.Key.A | Pad.Key.B)) Do("close");
    }

    private static string Key(string line) => line.Split(':')[0].Trim(); // French puts a space before the colon

    internal static void Do(string action)
    {
        var t = ModEntry.Text;
        switch (action)
        {
            case "open":
                if (CardTable.TableReader.Online) return;
                var here = Context; _at = 0;
                _lines = KeyGuide.Read(); var shown = _lines.Select(Key).ToHashSet(); // the game says it in its own words
                _lines.AddRange((t.Get(For("help." + here)) + "\n" + t.Get(For("help.everywhere"))).Split('\n').Where(l => !shown.Contains(Key(l))));
                Say(t.Get(For("help.open"), "name", t.Get($"help.{here}.name"), "count", _lines.Count) + " " + _lines[0]); break;
            case "close": if (_lines == null) return; _lines = null; _untilReleased = true; Say(t.Get("help.closed")); break;
            default:
                if (_lines == null) return; var to = _at + (action == "next" ? 1 : -1);
                if (to >= 0 && to < _lines.Count) { _at = to; Say(_lines[to]); } else Say(t.Get(to < 0 ? "review.top" : "review.end", "line", _lines[_at])); break;
        }
    }
    /// <summary>The words for the gamepad while that is in the player's hands.</summary>
    private static string For(string key) => Pad.InUse && ModEntry.Text.Has(key + ".pad") ? key + ".pad" : key;
    private static void Say(string s) => ModEntry.Speech.Say(s);

    /// <summary>The few keys worth knowing, once per kind of screen.</summary>
    public static string Hint(string screen)
    {
        var key = "hint." + screen; if (!ModEntry.Settings.Hints.On || !ModEntry.Text.Has(key) || !ModEntry.Seen.FirstTime(key)) return "";
        return ModEntry.Text.Get(For(key));
    }
}
