using System.Collections.Generic;
using System.Linq;
using Il2CppTMPro;
using UnityEngine;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>What is written on a card object, as shown: first the title, then everything else.</summary>
internal static class CardText
{
    public static List<string> Read(GameObject? card)
    {
        var lines = new List<string>(); var titles = 0; var stats = new string?[4];
        if (card == null) return lines;
        foreach (var t in card.GetComponentsInChildren<TMP_Text>(false))
        {
            if (t == null || !t.enabled) continue;
            var s = t.name.Contains("Title") ? TextCleaner.Title(t.text) : TextCleaner.Clean(t.text);
            if (t.name.Length == 8 && t.name.StartsWith("CardApp") && t.name[7] is >= '1' and <= '4' && s.Length > 1 && "+-\u2212".Contains(s[0])) { stats[(t.name[7] - '1' + 3) % 4] ??= s; continue; }
            if (s.Length == 0 || lines.Contains(s)) continue;
            if (t.name.Contains("Title")) lines.Insert(titles++, s); else lines.Add(s);
        }
        // equipment: CardApp1 is life (heart), 2 attack (sword), 3 defence (shield), 4 speed (boot); all zero on every other card
        if (stats.Any(v => v != null && v != "+0"))
            for (var i = 0; i < 4; i++) if (stats[i] is { } v) lines.Add(ModEntry.Text.Get(StatWords[i], "value", v));
        return lines;
    }
    public static readonly string[] StatWords = { "battle.attack", "battle.defense", "stat.speed", "stat.life" };
    /// <summary>One after the other as sentences: a full stop only where the game wrote no mark of its own.</summary>
    public static string Sentences(IEnumerable<string> parts) => string.Join(" ", parts.Select(p => p.Length > 0 && char.IsLetterOrDigit(p[^1]) ? p + "." : p));
    public static string Title(GameObject? card) => Read(card).FirstOrDefault() ?? "";
}
