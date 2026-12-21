using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game;

/// <summary>The little cards at the edge of the screen that show which key does what right now. The key is an icon, a different one
/// for the keyboard and for every kind of gamepad; the games change them when the player takes up another device.</summary>
internal static class KeyGuide
{
    private static readonly Regex Icon = new(@"symbol-(\w+)-(\d+)$", RegexOptions.Compiled);
    // looked at one by one; the keyboard shows the mouse for confirm and back, where Enter and Backspace do the same
    private static readonly Dictionary<string, string[]> Keys = new()
    {
        ["keyboard"] = new[] { "enter", "backspace", "=E", "=R", "escape", "=X", "arrows", "arrows", "=N", "=M", "arrows" },
        ["ps4"] = new[] { "circle", "cross", "triangle", "square", "=Options", "touchpad", "left_stick", "right_stick", "=L1", "=R1" },
        ["switch"] = new[] { "=A", "=B", "=X", "=Y", "plus", "minus", "left_stick", "right_stick", "=L", "=R", "right_button", "bottom_button", "top_button", "left_button", "plus" },
        ["xinput"] = new[] { "=B", "=A", "=Y", "=X", "menu", "view", "left_stick", "right_stick", "=LB", "=RB" },
        ["other"] = new[] { "right_button", "bottom_button", "top_button", "left_button", "=Start", "=Select", "left_stick", "right_stick", "=L", "=R" },
    };

    /// <summary>"E: Next objective", for every card that shows now.</summary>
    public static List<string> Read()
    {
        var r = new List<string>();
        try
        {
            var canvas = GameObject.Find("UICanvas")?.transform; if (canvas == null) return r;
            for (var i = 0; i < canvas.childCount; i++)
            {
                var card = canvas.GetChild(i); if (!card.gameObject.activeInHierarchy) continue;
                var sprite = card.Find("Base/AffiliatedImage")?.GetComponent<Image>()?.sprite?.name; if (sprite == null || Key(sprite) is not { } key) continue;
                var line = string.Join(". ", CardText.Read(card.gameObject)); if (line.Length == 0) continue;
                line = ModEntry.Text.Get("help.key", "key", key, "does", line); if (!r.Contains(line)) r.Add(line);
            }
        }
        catch (Exception e) { Log.Error("Key guide: " + e); }
        return r;
    }

    private static string? Key(string sprite)
    {
        var m = Icon.Match(sprite); if (!m.Success || !Keys.TryGetValue(m.Groups[1].Value, out var set)) return null;
        var n = int.Parse(m.Groups[2].Value); if (n < 1 || n > set.Length) return null;
        if (n <= 2 && m.Groups[1].Value == "keyboard" && Il2CppCardAnalogica.GameSystemInfo.Instance()?.OperateType == 1) n = 3 - n; // the option "confirm with Backspace"
        return set[n - 1].StartsWith('=') ? set[n - 1][1..] : ModEntry.Text.Get("key." + set[n - 1]);
    }
}
