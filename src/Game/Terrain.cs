using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Il2CppCardAnalogica;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game;

/// <summary>Words for field cards that carry only a picture. Keyed by the picture's file name (terrain.txt), because the
/// games reuse pictures under many card numbers. Coverage is checked by tools/check_terrain.py.</summary>
internal static class Terrain
{
    private static readonly Dictionary<string, string> Keys = new();
    private static readonly List<(string Start, string Key)> Families = new();
    private static readonly HashSet<string> Reported = new(), Things = new();

    static Terrain()
    {
        using var s = typeof(Terrain).Assembly.GetManifestResourceStream("VoiceOfCards.terrain.txt");
        if (s == null) { Log.Error("terrain.txt is missing from the build"); return; }
        using var r = new StreamReader(s);
        while (r.ReadLine() is { } line)
        {
            if (line.StartsWith("! ")) { Things.UnionWith(line[2..].Split(' ')); continue; }
            var kv = line.Split(" = "); if (line.StartsWith('#') || kv.Length != 2) continue;
            if (kv[0].EndsWith('*')) Families.Add((kv[0][..^1], kv[1])); else Keys[kv[0]] = kv[1];
        }
    }

    private static string? Key(string picture)
    {
        if (!Keys.TryGetValue(picture, out var key) && !Keys.TryGetValue(Base(picture), out key))
            key = Families.FirstOrDefault(f => picture.StartsWith(f.Start)).Key;
        if (key == null && Regex.IsMatch(picture, @"(-bk|_bk|_44)(_dlc\d)?$")) key = "silhouette"; // the games' endings for a blacked-out picture
        return key;
    }

    /// <summary>Other files with the same picture: another colouring, size or costume.</summary>
    private static string Base(string picture) => Regex.Replace(picture, @"(-A3|-ko|-a|_full|_coll|_dlc\d)+$", "");
    public static string Plain(CardMst? card) => Base(Picture(card));
    /// <summary>True when there are words for what the card shows.</summary>
    public static bool IsPicture(CardMst? card) => Picture(card) is { Length: > 0 } p && Key(p) != null;

    private static string Picture(CardMst? card) => card?.TextureTable?.Split('@')[0] ?? "";

    public static string? Name(CardMst? card)
    {
        var picture = Picture(card); if (picture.Length == 0) return null;
        if (Key(picture) is { } key) return ModEntry.Text.Get("terrain." + key);
        if (Reported.Add(picture)) Log.Warn($"No words for the picture {picture} (card {card!.CardMstID})");
        return null;
    }

    /// <summary>Stairs, a pit, a lever: the game gives these no name, but nobody who sees the map takes them for ground.</summary>
    public static bool IsThing(CardMst? card) => Picture(card) is { Length: > 0 } p && Key(p) is { } key && Things.Contains(key);

    /// <summary>An emptied chest keeps its name; only the picture shows that nothing is left in it.</summary>
    public static bool IsEmptied(CardMst? card) => Picture(card) is { Length: > 0 } p && Key(p) == "chest_open";

    /// <summary>A portrait: somebody stands there.</summary>
    public static bool IsPerson(CardMst? card) => card?.TextureTable?.Contains("_card_chara-") == true;

    public static bool IsMonster(CardMst? card) => card?.TextureTable?.Contains("_card_mons-") == true;

    /// <summary>The game draws two footprints on a card that leads out of the map.</summary>
    public static bool IsExit(CardMst? card) => card?.TextureEffect?.Contains("land-01-exit") == true;
}
