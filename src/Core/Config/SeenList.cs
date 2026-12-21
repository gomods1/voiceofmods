using System;
using System.Collections.Generic;
using System.IO;
namespace VoiceOfCards.Core.Config;

/// <summary>What the player has met already (pictures described, hints given), kept across restarts.</summary>
public sealed class SeenList
{
    private readonly HashSet<string> _seen = new(); private readonly string? _file;
    public SeenList(string? file)
    {
        _file = file; if (file == null || !File.Exists(file)) return;
        try { foreach (var l in File.ReadAllLines(file)) if (l.Length > 0) _seen.Add(l); } catch (Exception e) { Log.Warn($"List of seen things not read: {e.Message}"); }
    }
    /// <summary>True only the first time it is asked for this thing.</summary>
    public bool FirstTime(string what)
    {
        if (!_seen.Add(what)) return false;
        if (_file != null) try { Directory.CreateDirectory(Path.GetDirectoryName(_file)!); File.AppendAllText(_file, what + "\n"); } catch (Exception e) { Log.Warn($"List of seen things not saved: {e.Message}"); }
        return true;
    }
    public void Forget() { _seen.Clear(); try { if (_file != null) File.Delete(_file); } catch (Exception e) { Log.Warn($"List of seen things not deleted: {e.Message}"); } }
}
