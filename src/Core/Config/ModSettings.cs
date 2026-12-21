using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace VoiceOfCards.Core.Config;

/// <summary>One choice of the player among named values; the first value is the default.</summary>
public sealed class Setting
{
    public string Id { get; }
    public IReadOnlyList<string> Values { get; }
    public int Index { get; internal set; }
    public string Value => Values[Index];
    public bool On => Value == "on";
    internal Setting(string id, params string[] values) { Id = id; Values = values; }
}

/// <summary>What the player chose in the options of the game. The file only stores it: a line it cannot use is reported and the default stays.</summary>
public sealed class ModSettings
{
    public Setting Pictures { get; } = new("pictures", "first", "always", "never");
    public Setting Motions { get; } = new("motions", "on", "off");
    public Setting Movies { get; } = new("movies", "on", "off");
    public Setting Sight { get; } = new("sight", "on", "off");
    public Setting Voiced { get; } = new("voiced", "voice", "read");
    public Setting Hints { get; } = new("hints", "on", "off");
    public IReadOnlyList<Setting> All { get; }
    private readonly string? _file;

    public ModSettings(string? file)
    {
        _file = file; All = new[] { Pictures, Motions, Movies, Sight, Voiced, Hints };
        if (file == null || !File.Exists(file)) return;
        try { foreach (var line in File.ReadAllLines(file)) Read(line); } catch (Exception e) { Log.Warn($"Settings not read: {e.Message}"); }
    }

    private void Read(string line)
    {
        if (line.Trim().Length == 0) return;
        var p = line.Split('=', 2); var s = All.FirstOrDefault(x => x.Id == p[0].Trim()); var i = s == null || p.Length < 2 ? -1 : s.Values.ToList().IndexOf(p[1].Trim());
        if (i < 0) Log.Warn($"Setting not understood: '{line}'"); else s!.Index = i;
    }

    public Setting? Find(string id) => All.FirstOrDefault(s => s.Id == id);
    public void Set(Setting s, int index) { if (index < 0 || index >= s.Values.Count || index == s.Index) return; s.Index = index; Save(); }
    public void Reset() { foreach (var s in All) s.Index = 0; Save(); }

    private void Save()
    {
        if (_file == null) return;
        try { Directory.CreateDirectory(Path.GetDirectoryName(_file)!); File.WriteAllLines(_file, All.Select(s => $"{s.Id}={s.Value}")); }
        catch (Exception e) { Log.Warn($"Settings not saved: {e.Message}"); }
    }
}
