using System.Collections.Generic;
using System.Linq;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Core.Buffers;

/// <summary>Ctrl+Up/Down move inside the current buffer, Ctrl+Left/Right change buffer.</summary>
public sealed class BufferManager
{
    private readonly List<AnnouncementBuffer> _all = new();
    private int _current;
    public AnnouncementBuffer Focus { get; }
    public AnnouncementBuffer Story { get; }
    public AnnouncementBuffer Events { get; }
    public AnnouncementBuffer CurrentBuffer => _all[_current];

    public BufferManager()
    {
        Focus = Register(new AnnouncementBuffer("buffer.focus", startOnTop: true));
        Story = Register(new AnnouncementBuffer("buffer.story"));
        Events = Register(new AnnouncementBuffer("buffer.events"));
    }

    public AnnouncementBuffer Register(AnnouncementBuffer b) { _all.Add(b); return b; }

    /// <summary>The focused thing becomes the current buffer, holding only itself.</summary>
    public void SetFocus(FocusReadout r)
    {
        Focus.Set(new[] { r.Summary }.Concat(r.Details).Select(TextCleaner.Clean));
        Focus.ToTop();
        _current = _all.IndexOf(Focus);
    }

    /// <summary>A value of the focused thing changed while it is being read: nothing is said, the place in the details stays.</summary>
    public void RefreshFocus(FocusReadout r) => Focus.Refresh(new[] { r.Summary }.Concat(r.Details).Select(TextCleaner.Clean));

    public void ClearFocus() => Focus.Clear();

    public (string? Line, bool AtEdge) Deeper() => CurrentBuffer.Deeper();
    public (string? Line, bool AtEdge) TowardTop() => CurrentBuffer.TowardTop();

    /// <summary>Next non-empty buffer in that direction, or null when every buffer is empty.</summary>
    public AnnouncementBuffer? Switch(int direction)
    {
        for (var i = 1; i <= _all.Count; i++)
        {
            var n = ((_current + direction * i) % _all.Count + _all.Count) % _all.Count;
            if (_all[n].Count == 0) continue;
            _current = n; _all[n].ToTop(); return _all[n];
        }
        return null;
    }
}
