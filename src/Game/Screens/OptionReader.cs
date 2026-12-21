using Il2CppCardAnalogica;
using Il2CppUIFramework;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>The values of one setting, laid out as cards: which one is lit, which one is in use, and what the setting is for.</summary>
internal sealed class OptionReader : IScreenReader
{
    public string Id => "option";
    private OptionItemMenuBase? _menu; private int _explained;

    public bool IsActive(string scene)
    {
        _menu = MenuReader.Listener?.TryCast<OptionItemMenuBase>(); if (!MenuReader.IsOpen || MenuReader.Listener?.TryCast<SubMenu>() != null) _explained = 0; // a question over the values is not leaving them
        return _menu != null && Current != null;
    }
    private MenuCardButton? Current => _menu!.buttonList?.Current()?.TryCast<MenuCardButton>();

    /// <summary>The menu turns the card of the value in use and keeps it in this list. The other menus of this family (credits,
    /// leave the game, delete, reset) are lists of actions: nothing there is "in use".</summary>
    private bool InUse(MenuCardButton b)
    {
        if (_menu!.TryCast<OtherItemMenu>() != null || _menu.TryCast<CreditItemMenu>() != null || _menu.TryCast<DeleteDataItemMenu>() != null || _menu.TryCast<SoundItemMenuReset>() != null) return false;
        // a language stays in that list after "No" to the question that follows: ask for the language itself
        if (_menu.TryCast<LanguageItemMenuText>() is { } text) return text.GetTextLanguageIndex() == _menu.buttonList.GetCurrentIndex();
        if (_menu.TryCast<LanguageItemMenuVoice>() is { } voice) return voice.GetVoiceLanguageIndex() == _menu.buttonList.GetCurrentIndex();
        var l = _menu.flipCardList; for (var i = 0; l != null && i < l.Count; i++) if (l[i]?.Pointer == b.Pointer) return true;
        return false;
    }

    public string? FocusKey() => _menu!.isListening ? $"{_menu.GetInstanceID()}:{Current!.GetInstanceID()}:{InUse(Current)}" : null; // false while cards move

    public FocusReadout? ReadFocus()
    {
        var t = ModEntry.Text; var b = Current!; var lines = CardText.Read(b.GetCard()?.GetCardContainer()); var i = _menu!.buttonList.GetCurrentIndex();
        if (lines.Count == 0) return null;
        var name = string.Join(", ", lines);
        // both cards carry the same words, one in red and one underlined
        if (_menu.TryCast<TextHighlightMenu>() != null && _menu.itemContainer?.GetCard(i)?.TryCast<OptionMenuCardTextHighlight>() is { } h) name += ", " + t.Get(h.HighlightType == 0 ? "option.red" : "option.underlined");
        if (_menu.TryCast<ComponentItemMenu>() is { } parts)
        {
            // the coin badge: it belongs to an extra that is sold apart; the grey card: the player does not have it yet
            if (_menu.itemContainer?.TryCast<ComponentItemContainer>()?.GetMst(i) is { DLCSetID: > 0 }) name = t.Get("option.extra", "name", name);
            if (!parts.CheckComponentOpenSwitch(i)) name = t.Get("item.unavailable", "name", name);
        }
        if (InUse(b)) name = t.Get("option.in_use", "name", name);
        var about = CardText.Read(_menu.itemContainer?.DescriptionCard?.GetCardContainer());
        var first = _explained != _menu.GetInstanceID(); _explained = _menu.GetInstanceID();
        var r = new FocusReadout(first && about.Count > 0 ? CardText.Sentences(about) + " " + name : name); about.ForEach(l => r.Add(l));
        return r.Add(t.Get("position", "n", i + 1, "total", _menu.buttonList.Length()));
    }
}
