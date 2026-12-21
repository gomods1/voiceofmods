using UnityEngine;
namespace VoiceOfCards.Game;

/// <summary>Ctrl+arrows read the review buffers, F2 repeats. Reading never changes the game.</summary>
internal static class ReviewKeys
{
    private static bool Ctrl => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
    /// <summary>While Ctrl is held the game must not see the arrows too.</summary>
    public static void Install() { Hooks.InputHooks.Claimed = () => Ctrl || MapCursor.ClaimsKeys; Hooks.InputHooks.Allowed = () => Ctrl ? 0 : MapCursor.Passes; }

    public static void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2)) { Do("repeat"); return; }
        MapCursor.Update(Ctrl);
        if (!Ctrl) return;
        if (Input.GetKeyDown(KeyCode.UpArrow)) Do("deeper"); else if (Input.GetKeyDown(KeyCode.DownArrow)) Do("top");
        else if (Input.GetKeyDown(KeyCode.RightArrow)) Do("next"); else if (Input.GetKeyDown(KeyCode.LeftArrow)) Do("previous");
    }

    internal static void Do(string action)
    {
        var b = ModEntry.Buffers; var t = ModEntry.Text;
        switch (action)
        {
            case "repeat": Say(ModEntry.Speech.LastSpoken.Length > 0 ? ModEntry.Speech.LastSpoken : t.Get("review.empty")); break;
            case "next": case "previous":
                var s = b.Switch(action == "next" ? 1 : -1);
                Say(s == null ? t.Get("review.empty") : t.Get("review.buffer", "name", t.Get(s.Name), "count", s.Count)); break;
            default:
                var (line, edge) = action == "deeper" ? b.Deeper() : b.TowardTop();
                Say(line == null ? t.Get("review.empty") : edge ? t.Get(action == "deeper" ? "review.end" : "review.top", "line", line) : line); break;
        }
    }
    private static void Say(string s) => ModEntry.Speech.Say(s);
}
