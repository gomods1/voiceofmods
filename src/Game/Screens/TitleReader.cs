using Il2CppCardAnalogica;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>Title menu: a row of cards, moved with left and right.</summary>
internal sealed class TitleReader : IScreenReader
{
    public string Id => "title";
    private static TitleView? View => GameScenes.Active?.TryCast<TitleScene>()?.view;
    public bool IsActive(string scene) => scene == nameof(TitleScene);

    public string? FocusKey()
    {
        var v = View; var cards = v?.titleMenuCards;
        // isInput is the game's own "the menu accepts the arrows now" flag
        return v == null || cards == null || !v.isInput || v.buttonSelectIndex < 0 || v.buttonSelectIndex >= cards.Count ? null : v.buttonSelectIndex.ToString();
    }

    public FocusReadout? ReadFocus()
    {
        var v = View!; var i = v.buttonSelectIndex; var lines = CardText.Read(v.titleMenuCards[i].ParentGameObject);
        if (lines.Count == 0) return null;
        // TitleView greys out "continue" when the game finds no save (TitleMenu_LoadGame is card 0 in all three games)
        var locked = i == 0 && !v.existSaveFile;
        var r = new FocusReadout(locked ? ModEntry.Text.Get("item.unavailable", "name", lines[0]) : lines[0], locked ? ModEntry.Text.Get("title.nosave") : null); lines.GetRange(1, lines.Count - 1).ForEach(l => r.Add(l));
        return r.Add(ModEntry.Text.Get("position", "n", i + 1, "total", v.titleMenuCards.Count));
    }
}
