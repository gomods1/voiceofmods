#if DEV
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Il2CppCardAnalogica;
namespace VoiceOfCards.Game.Dev;

/// <summary>Lists every scene of the game: opens the raw maps (tools/extract_maps.py) with the game's own reader and writes one line per
/// event command. Only data is built; nothing is shown or run.</summary>
internal static class Events
{
    private const BindingFlags Own = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private static readonly Dictionary<Type, PropertyInfo[]> Known = new();
    private static readonly string[] Lists = { "map", "enter", "encounter", "preenter" };

    /// <summary>folder: reads folder/*.bytes, writes folder/../events.tsv.</summary>
    public static string Write(string folder)
    {
        var b = new StringBuilder("map\tlist\tevent\tcard\tpage\tn\tcommand\tvalues\n"); int maps = 0, commands = 0; var errors = new List<string>();
        foreach (var file in Directory.GetFiles(folder, "*.bytes").OrderBy(f => f))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            try
            {
                var map = new MapInfo(); map.Load(new Il2CppSystem.IO.BinaryReader(new Il2CppSystem.IO.MemoryStream(File.ReadAllBytes(file)))); maps++;
                for (var list = 0; list < Lists.Length; list++)
                    for (var e = 0; e < map.GetEventCount(list); e++)
                    {
                        var info = map.GetEventInfo(list, e); var pages = info.pageList;
                        for (var p = 0; pages != null && p < pages.Count; p++)
                            for (var n = 0; pages[p].cmdList is { } all && n < all.Count; n++, commands++)
                                b.Append($"{id}\t{Lists[list]}\t{info.EventID}\t{info.MapCardID}\t{p}\t{n}\t").Append(Row(all[n])).Append('\n');
                    }
            }
            catch (Exception x) { errors.Add($"{id}: {(x.InnerException ?? x).Message.Split('\n')[0]}"); }
        }
        File.WriteAllText(Path.Combine(folder, "..", "events.tsv"), b.ToString());
        return $"{maps} maps, {commands} commands, {errors.Count} errors {string.Join(" | ", errors.Take(4))}";
    }

    /// <summary>folder: writes folder/../layouts.tsv, where every card of every map lies at first and what it is.</summary>
    public static string Layouts(string folder)
    {
        var b = new StringBuilder("map\tcard\tcolumn\trow\tback\twall\thidden\tpicture\n"); var maps = 0;
        foreach (var file in Directory.GetFiles(folder, "*.bytes").OrderBy(f => f))
        {
            var map = new MapInfo(); try { map.Load(new Il2CppSystem.IO.BinaryReader(new Il2CppSystem.IO.MemoryStream(File.ReadAllBytes(file)))); maps++; } catch { continue; } // one file is no map
            var l = map.GetCardInfoList();
            for (var i = 0; l != null && i < l.Count; i++)
                if (l[i] is { } c)
                    b.Append(FormattableString.Invariant($"{Path.GetFileNameWithoutExtension(file)}\t{c.MapCardID}\t{c.MapX / Math.Max(1, c.GetCardWidth()):0.##}\t{c.MapY / Math.Max(1, c.GetCardHeight()):0.##}\t{(c.DefaultBack ? 1 : 0)}\t{(c.NotPass ? 1 : 0)}\t{(c.Invisible ? 1 : 0)}\t{CardMstList.Instance()?.Get(c.CardMstID)?.TryCast<CardMst>()?.TextureTable}\n"));
        }
        File.WriteAllText(Path.Combine(folder, "..", "layouts.tsv"), b.ToString()); return $"{maps} maps";
    }

    private static string Row(EventCmd? c)
    {
        var o = Inspector.Real(c); if (o == null) return "null\t";
        return o.GetType().Name.Replace("EventCmd", "") + "\t" + Values(o, 0);
    }

    private static string Values(object o, int depth)
    {
        var t = o.GetType();
        if (!Known.TryGetValue(t, out var props))
            Known[t] = props = t.GetProperties(Own).Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && !p.Name.StartsWith("_") && !p.GetMethod!.IsStatic).GroupBy(p => p.Name.ToLowerInvariant()).Select(g => g.First()).ToArray();
        return string.Join(" ", props.Select(p => Value(p, o, depth)).Where(s => s.Length > 0));
    }

    private static string Value(PropertyInfo p, object o, int depth)
    {
        try
        {
            var v = p.GetValue(o); if (v == null) return "";
            if (v is string s) return s.Length == 0 ? "" : $"{p.Name}=\"{s.Replace("\n", "\\n").Replace("\t", " ").Replace("\r", "")}\"";
            if (v is bool f) return f ? p.Name : "";
            if (v.GetType().IsPrimitive || v.GetType().IsEnum) return v.ToString() is "0" or "None" ? "" : $"{p.Name}={v}";
            if (depth > 1 || v.GetType().Namespace?.StartsWith("UnityEngine") == true) return "";
            if (v.GetType().GetProperty("Count") is { } count && v.GetType().GetProperty("Item") is { } item && item.GetIndexParameters()[0].ParameterType == typeof(int))
            {
                var n = (int)count.GetValue(v)!; var l = new List<string>();
                for (var i = 0; i < Math.Min(n, 12); i++) if (item.GetValue(v, new object[] { i }) is { } x) l.Add(x is string || x.GetType().IsPrimitive ? x.ToString()! : Values(Inspector.Real(x)!, depth + 1));
                return n == 0 ? "" : $"{p.Name}=[{string.Join("; ", l)}]";
            }
            // a number that may also come from a game variable is an object of its own
            return v.GetType().Name is "SelectParamInfo" or "EventCmdDiceRollComparisonInfo" ? $"{p.Name}={{{Values(v, depth + 1)}}}" : "";
        }
        catch { return ""; }
    }
}
#endif
