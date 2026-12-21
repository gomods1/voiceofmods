using System.Linq;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>Save and load: the four slots, and the question "load this data?" over them. Both keep their choice in a list of their
/// own and light the card themselves, so the menu reader never hears of it.</summary>
internal sealed class SaveReader : IScreenReader
{
    public string Id => "save";
    private SaveView? _slots; private YesNoView? _question; private System.IntPtr _asked;
    private int _looked = -100;
    private float _answered = -10; // when a question went away: a slot that was just saved to fills in a moment later

    public bool IsActive(string scene)
    {
        if (!MenuReader.IsOpen) { _slots = null; _question = null; _asked = default; return false; }
        if (Time.frameCount - _looked >= 10)
        {
            _looked = Time.frameCount; var had = _question != null; _question = Object.FindObjectOfType<YesNoView>(); if (had && _question == null) _answered = Time.unscaledTime;
            _slots = Object.FindObjectsOfType<SaveView>().FirstOrDefault(v => v.isActiveAndEnabled); // the load screen is a SaveView too
            if (_question == null) _asked = default;
        }
        return Current != null;
    }

    private MenuCardButton? Current => (_question != null ? _question.buttons : _slots != null ? _slots.buttonList : null)?.Current()?.TryCast<MenuCardButton>() is { } b && b != null ? b : null;
    private Component Owner => _question != null ? _question : _slots!;

    public string? FocusKey()
    {
        var listening = _question != null ? _question.IsListening() : _slots!.IsListening(); // false while cards still slide in
        if (!listening || Time.unscaledTime - _answered < 0.6f || (_question == null && _slots!.isSaving)) return null;
        // a slot's text is part of its identity: after saving, the same slot has something new to say
        return $"{Owner.GetInstanceID()}:{Current!.GetInstanceID()}:{(_question == null ? string.Join("|", CardText.Read(Current.GetCard()?.GetCardContainer())) : "")}";
    }

    public FocusReadout? ReadFocus()
    {
        var card = Current!.GetCard(); var lines = CardText.Read(card?.GetCardContainer()); if (lines.Count == 0) return null;
        if (_question == null)
        {
            if (card?.TryCast<MenuCard3DSave>() is { HasData: false }) return new FocusReadout(ModEntry.Text.Get("save.empty", "slot", lines[0]));
            return new FocusReadout(string.Join(", ", lines));
        }
        if (_asked == _question.Pointer) return new FocusReadout(lines[0]);
        // the question is told once, before the answer that is selected when it opens
        var asked = CardText.Read(_question.desc?.gameObject); if (asked.Count == 0) return null;
        _asked = _question.Pointer; return new FocusReadout(CardText.Sentences(asked) + " " + lines[0]);
    }
}
