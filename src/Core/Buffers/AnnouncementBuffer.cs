using System;
using System.Collections.Generic;
using System.Linq;
namespace VoiceOfCards.Core.Buffers;

/// <summary>A reviewable list of lines. Index 0 is the top: the newest event, or the focused thing's name.</summary>
public sealed class AnnouncementBuffer
{
    private readonly List<string> _items = new();
    private readonly int _max;
    private readonly int _start;
    public string Name { get; }
    public int Cursor { get; private set; }
    public int Count => _items.Count;
    public string? Current => Cursor >= 0 && Cursor < _items.Count ? _items[Cursor] : null;

    /// <param name="startOnTop">True for a focused thing: line 0 was just spoken, so the next press reads line 1.</param>
    public AnnouncementBuffer(string name, int max = 200, bool startOnTop = false)
    { Name = name; _max = max; _start = startOnTop ? 0 : -1; Cursor = _start; }

    public void Add(string item)
    {
        _items.Insert(0, item);
        if (Cursor >= 0) Cursor++;
        if (_items.Count > _max) _items.RemoveAt(_items.Count - 1);
        Cursor = Math.Min(Cursor, _items.Count - 1);
    }

    /// <summary>Replaces the content. The cursor only resets when the content really changed.</summary>
    public void Set(IEnumerable<string> lines)
    {
        var next = lines.Where(l => !string.IsNullOrWhiteSpace(l)).Take(_max).ToList();
        if (next.SequenceEqual(_items)) return;
        _items.Clear(); _items.AddRange(next); Cursor = _start;
    }

    /// <summary>The same lines with newer values: the reader keeps their place.</summary>
    public void Refresh(IEnumerable<string> lines) { var at = Cursor; Set(lines); Cursor = Math.Min(at, _items.Count - 1); }

    public void Clear() { _items.Clear(); Cursor = _start; }
    public void ToTop() => Cursor = _start;

    /// <summary>Returns the line and whether the end was already reached.</summary>
    public (string? Line, bool AtEdge) Deeper()
    {
        if (_items.Count == 0) return (null, true);
        if (Cursor >= _items.Count - 1) { Cursor = _items.Count - 1; return (_items[Cursor], true); }
        return (_items[++Cursor], false);
    }

    public (string? Line, bool AtEdge) TowardTop()
    {
        if (_items.Count == 0) return (null, true);
        if (Cursor <= 0) { Cursor = 0; return (_items[0], true); }
        return (_items[--Cursor], false);
    }
}
