using System.Collections.Generic;
namespace VoiceOfCards.Core.Buffers;

/// <summary>What focusing something says (Summary) and what Ctrl+Up reads afterwards (Details).</summary>
public sealed class FocusReadout
{
    public string Summary { get; }
    public List<string> Details { get; } = new();
    public FocusReadout(string summary, params string?[] details)
    { Summary = summary; foreach (var d in details) Add(d); }
    public FocusReadout Add(string? detail) { if (!string.IsNullOrWhiteSpace(detail)) Details.Add(detail!); return this; }
}
