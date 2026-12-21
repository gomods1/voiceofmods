using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace VoiceOfCards.Core.Text;

/// <summary>Turns the game's on-screen text into something worth hearing.</summary>
public static class TextCleaner
{
    private static readonly Regex Sprite = new(@"<sprite[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Ruby = new(@"<r(?:uby)?=[^>]*>(.*?)</r(?:uby)?>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Break = new(@"<br\s*/?>|<page>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Tag = new(@"</?[a-zA-Z#][^<>]*>", RegexOptions.Compiled);
    private static readonly Regex Space = new(@"[ \t\u00A0\u3000\u200B\uFEFF]+", RegexOptions.Compiled);
    private static readonly Regex Cjk = new(@"[\u3040-\u30FF\u3400-\u9FFF\uAC00-\uD7AF\uFF00-\uFFEF]", RegexOptions.Compiled);
    private static readonly Regex Place = new(@"(?<=\p{L}{3}\.?)/(?=[\p{L}\d])", RegexOptions.Compiled); // "Royal castle/Hall", not "21/21", "20/12/2026" or "km/h"
    private static readonly Regex Label = new(@"【\s*([^】]*?)\s*】@?", RegexOptions.Compiled); // a condition's name: "【Veneno】@Cada vez que..."
    private static readonly Regex Arrow = new(@"(?<=[\p{L}\d]) ?[↑↓]", RegexOptions.Compiled); // "ATK ↓": most voices say nothing for an arrow
    /// <summary>What an arrow behind a value is called, in the language of the mod.</summary>
    public static string Up = "up", Down = "down";
    private const string Enders = ".!?…:;,。！？、」』)\"”»";

    public static string Clean(string? raw) => Clean(raw, false);
    /// <summary>A title is one thought, however it is broken on the card.</summary>
    public static string Title(string? raw) => Clean(raw, true);
    private static string Clean(string? raw, bool oneLine)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var t = raw!.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\\n", "\n");
        t = Ruby.Replace(t, "$1");
        t = Break.Replace(t, "\n");
        t = Sprite.Replace(t, " ");
        t = Label.Replace(t, m => m.Groups[1].Value + (t[(m.Index + m.Length)..].Trim().Length == 0 ? "" : Cjk.IsMatch(m.Groups[1].Value) ? "。\n" : ".\n")); // a name, then what it does
        t = Arrow.Replace(t, m => " " + (m.Value[^1] == '↑' ? Up : Down));
        t = string.Concat(Tag.Replace(t, "").Select(Narrow));
        t = Place.Replace(t, ", ");
        var lines = t.Split('\n').Select(l => Space.Replace(l, " ").Trim()).Where(l => l.Length > 0).ToList();
        return string.Concat(Join(lines, oneLine)).Trim();
    }

    /// <summary>The games write some numbers with full-width letters, digits and signs ("20Ｇ", "＋3"), which not every voice reads.</summary>
    private static char Narrow(char c) => c is >= '０' and <= '９' or >= 'Ａ' and <= 'Ｚ' or >= 'ａ' and <= 'ｚ' or '＋' or '－' or '％' or '／' ? (char)(c - 0xFEE0) : c;

    // A line that ends a thought becomes a pause; a hard wrap inside a sentence does not.
    private static IEnumerable<string> Join(List<string> lines, bool oneLine)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            yield return lines[i];
            if (i + 1 == lines.Count) yield break;
            var last = lines[i][^1]; var next = lines[i + 1][0];
            if (Enders.IndexOf(last) >= 0) yield return " ";
            else if (Cjk.IsMatch(last.ToString()) && Cjk.IsMatch(next.ToString())) yield return "";
            else yield return !oneLine && IsStart(lines[i + 1]) && !IsShortWord(lines[i]) ? ". " : " ";
        }
    }

    /// <summary>A capital opens a new thought, also behind "¿" or "¡".</summary>
    private static bool IsStart(string line) => char.IsUpper(line[0]) || (line.Length > 1 && line[0] is '¿' or '¡' && char.IsUpper(line[1]));
    private static bool IsShortWord(string line) => line[(line.LastIndexOf(' ') + 1)..].Length <= 3;
}
