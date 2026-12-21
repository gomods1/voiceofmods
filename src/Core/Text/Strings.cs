using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace VoiceOfCards.Core.Text;

/// <summary>The mod's own strings, one embedded JSON file per language, English as fallback.</summary>
public sealed class Strings
{
    private static readonly Regex Slot = new(@"\{(\w+)\}", RegexOptions.Compiled);
    private readonly Dictionary<string, Dictionary<string, string>> _tables;
    private readonly HashSet<string> _reported = new();
    private Dictionary<string, string> _active;
    public string Language { get; private set; } = "en";
    public IEnumerable<string> Languages => _tables.Keys;

    public Strings(Dictionary<string, Dictionary<string, string>> tables) { _tables = tables; _active = tables["en"]; }

    public static Strings LoadEmbedded(Assembly assembly)
    {
        var tables = new Dictionary<string, Dictionary<string, string>>();
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.Contains(".lang.") && n.EndsWith(".json")))
        {
            using var s = new StreamReader(assembly.GetManifestResourceStream(name)!);
            var lang = name[(name.IndexOf(".lang.", StringComparison.Ordinal) + 6)..^5];
            try { tables[lang] = JsonSerializer.Deserialize<Dictionary<string, string>>(s.ReadToEnd())!; } catch (JsonException e) { Log.Error($"Strings of '{lang}' cannot be read: {e.Message}"); }
        }
        return new Strings(tables);
    }

    public bool Use(string language)
    {
        var known = _tables.TryGetValue(language, out var t);
        if (!known) Log.Warn($"No mod strings for language '{language}', using English");
        _active = t ?? _tables["en"]; Language = known ? language : "en";
        return known;
    }

    public bool Has(string key) => _tables["en"].ContainsKey(key);

    /// <summary>Get("card.position", "n", 2, "total", 5)</summary>
    public string Get(string key, params object?[] args)
    {
        if (!_active.TryGetValue(key, out var s))
        {
            if (_reported.Add(Language + key)) Log.Warn($"Missing string '{key}' in '{Language}'");
            if (!_tables["en"].TryGetValue(key, out s)) return key;
        }
        return args.Length == 0 ? s : Slot.Replace(s, m =>
        {
            for (var i = 0; i + 1 < args.Length; i += 2) if ((string)args[i]! == m.Groups[1].Value) return args[i + 1]?.ToString() ?? "";
            return m.Value;
        });
    }
}
