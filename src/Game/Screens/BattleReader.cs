using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>The player's turn: the hand of skill and item cards, then the target. The game keeps both in one list with one
/// index, so the focus is whatever that index points at. Reading only; the game's own keys choose.</summary>
internal sealed class BattleReader : IScreenReader
{
    public string Id => "battle";
    internal static BattleScene? Scene => GameScenes.Active?.TryCast<BattleScene>() is { } s && s.TryCast<MultiplayScene>() == null ? s : null; // the card game's table is a BattleScene too
    public bool IsActive(string scene) => Scene != null;

    // the numbers behind these states differ between the games, the names do not
    private static string Step(BattleScene s) => s.sceneState.ToString() == "LoopBattle" ? s.battleSelectState.ToString() : "";
    private static bool Choosing(string step) => step is "SelectWait" or "LoopEenemySelect";

    private static GameObject? Chosen(BattleScene s)
    { var l = s.choiceObjectList; return l == null || s.selectIndex < 0 || s.selectIndex >= l.Count ? null : l[s.selectIndex]; }

    /// <summary>Includes the unit's action count: the same card on the next turn is a new question.</summary>
    public string? FocusKey()
    {
        var s = Scene; if (s?.activeUnit == null || !s.activeUnit.IsPlayer()) return null;
        var step = Step(s); var o = Choosing(step) ? Chosen(s) : null;
        return o == null ? null : $"{s.activeUnit.ManageID}:{s.activeUnit.GetLogActionCount()}:{step}:{o.GetInstanceID()}";
    }

    public FocusReadout? ReadFocus()
    {
        var s = Scene!; var o = Chosen(s)!; var t = ModEntry.Text; var units = BattlePartyManager.Instance();
        var place = t.Get("position", "n", s.selectIndex + 1, "total", s.choiceObjectList.Count);
        if (Step(s) == "LoopEenemySelect" && units.GetUnitParent(o) is { } target) return Units.Describe(target).Add(place);
        var lines = CardText.Read(o);
        // between two steps the list still holds the fighters of the last one, whose object only shows a life total
        if (lines.Count == 0 || !lines[0].Any(char.IsLetter)) return null;
        var card = units.GetSkillCard(o) ?? units.GetItemCard(o);
        var locked = card != null && !s.activeUnit.IsUseCommandCard(card);
        var r = new FocusReadout(locked ? t.Get("item.unavailable", "name", lines[0]) : lines[0]);
        for (var i = 1; i < lines.Count; i++) r.Add(lines[i]);
        return r.Add(place);
    }
}
