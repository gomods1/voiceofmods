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

    /// <summary>The details turn every card on the table round: what makes a fighter stronger or weaker, and the event card that changes the rules.
    /// Left and right go along one side, up and down change the side, confirming holds the card up.</summary>
    private static CardObject3D? Detail(BattleScene s) => s.playStateCase.ToString() is "LoopUnitStatus" or "LoopUnitStatusZoom" && s.detailsObjectList is { } l && s.detailsIndex >= 0 && s.detailsIndex < l.Count ? l[s.detailsIndex] : null;

    /// <summary>The event card lies beside the fighters: said once when the details open, afterwards among the details of each.</summary>
    private static FocusReadout ReadDetail(BattleScene s, string said)
    {
        var law = s.detailsGmCard is { } g && g.ParentGameObject != null && g.ParentGameObject.activeInHierarchy ? CardText.Sentences(CardText.Read(g.ParentGameObject)) : "";
        var place = ModEntry.Text.Get("position", "n", s.detailsIndex + 1, "total", s.detailsObjectList.Count); var first = law.Length > 0 && law != _law; _law = law;
        return new FocusReadout(first ? said + " " + law : said, place, law);
    }
    private static string _law = "";

    /// <summary>Fleeing: two cards say how good the chances are and what the dice must show, then "flee" or "cancel". The dice themselves are
    /// told by the battle watcher, the card with the outcome here.</summary>
    private static string? Flight(BattleScene s) => s.escapeStateState.ToString() switch
    {
        "Select" => $"flee:{s.escapeSelectIndex}",
        "NoEscape" or "ResultTouch" when Said(s) is { Length: > 0 } text && text != _asked => "flee:" + text,
        _ => null
    };
    private static string _asked = "";
    private static string Said(BattleScene s) =>
        string.Join("\n", new[] { s.escapeDescCard1, s.escapeDescCard2, s.escapeDescCard3 }.Where(c => c != null && c.ParentGameObject != null && c.ParentGameObject.activeInHierarchy).Select(c => CardText.Sentences(CardText.Read(c.ParentGameObject))));
    private static FocusReadout? ReadFlight(BattleScene s)
    {
        var said = Said(s); if (said.Length == 0) return null;
        if (s.escapeStateState.ToString() != "Select") { var old = _asked.Split('\n'); _asked = said; return new FocusReadout(string.Join(" ", said.Split('\n').Where(l => !old.Contains(l)))); }
        var l = s.escapeChoiceCardList; if (l == null || s.escapeSelectIndex < 0 || s.escapeSelectIndex >= l.Count) return null;
        var choice = CardText.Title(l[s.escapeSelectIndex]?.ParentGameObject); if (choice.Length == 0) return null;
        var place = ModEntry.Text.Get("position", "n", s.escapeSelectIndex + 1, "total", l.Count); var first = _asked.Length == 0; _asked = said;
        return new FocusReadout(first ? CardText.Sentences(said.Split('\n').Append(choice)) : choice, said.Split('\n').Append(place).ToArray());
    }

    /// <summary>Includes the unit's action count: the same card on the next turn is a new question.</summary>
    public string? FocusKey()
    {
        var s = Scene; if (s?.activeUnit == null || !s.activeUnit.IsPlayer() || s.isBattleEscape) { _asked = _law = ""; return null; }
        var step = Step(s); if (step == "BattleEscape") return Flight(s); _asked = ""; if (step != "BattleDetails") _law = "";
        if (step == "BattleDetails") return Detail(s) is { } card ? $"details:{card.Pointer}:{s.playStateCase}" : null; var o = Choosing(step) ? Chosen(s) : null;
        return o == null ? null : $"{s.activeUnit.ManageID}:{s.activeUnit.GetLogActionCount()}:{step}:{o.GetInstanceID()}";
    }

    public FocusReadout? ReadFocus()
    {
        var s = Scene!; var at = Step(s);
        if (at == "BattleEscape") return ReadFlight(s);
        if (at == "BattleDetails") return Detail(s) is { } d && CardText.Read(d.ParentGameObject).Where(l => !l.All(char.IsDigit)).ToList() is { Count: > 0 } all ? ReadDetail(s, CardText.Sentences(all)) : null;
        var o = Chosen(s)!; var t = ModEntry.Text; var units = BattlePartyManager.Instance();
        var place = t.Get("position", "n", s.selectIndex + 1, "total", s.choiceObjectList.Count);
        if (Step(s) == "LoopEenemySelect" && units.GetUnitParent(o) is { } target) return Units.Describe(target).Add(place);
        var lines = CardText.Read(o);
        // between two steps the list still holds the fighters of the last one, whose object only shows a life total
        if (lines.Count == 0 || !lines[0].Any(char.IsLetter)) return null;
        var card = units.GetSkillCard(o) ?? units.GetItemCard(o);
        var locked = card != null && !s.activeUnit.IsUseCommandCard(card);
        if (CardText.Stars(card?.CardMstID ?? 0) is { Length: > 0 } stars) lines[0] += ", " + stars;
        var r = new FocusReadout(locked ? t.Get("item.unavailable", "name", lines[0]) : lines[0]);
        for (var i = 1; i < lines.Count; i++) r.Add(lines[i]);
        return r.Add(place);
    }
}
