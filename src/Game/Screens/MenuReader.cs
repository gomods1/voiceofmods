using System.Collections.Generic;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
using VoiceOfCards.Game.Hooks;
namespace VoiceOfCards.Game.Screens;

/// <summary>Every menu made of cards: main menu, its sections, save slots, yes/no questions. The games highlight the chosen
/// card through two functions, whatever the screen, so the last highlighted card that still is highlighted is the focus.</summary>
internal sealed class MenuReader : IScreenReader
{
    public string Id => "menu";
    private static MenuCardButton? _card;
    private static TopMenuCard? _section;

    public static void Install(HarmonyLib.Harmony h)
    {
        Patcher.Try(h, typeof(MenuCardButton), nameof(MenuCardButton.Highlight), postfix: AfterCard);
        Patcher.Try(h, typeof(TopMenuCard), nameof(TopMenuCard.Highlight), postfix: AfterSection);
    }
    private static void AfterCard(MenuCardButton __instance) { _card = __instance; _section = null; }
    private static void AfterSection(TopMenuCard __instance) { _section = __instance; _card = null; }

    /// <summary>Confirming does nothing here: an empty list, or a card of the collection that is not unlocked yet.</summary>
    public static bool Inert => IsOpen && (EmptyList() != null || (_card != null && Listener?.TryCast<Collection>() != null));
    public static bool IsOpen => Main?.IsMenuActive() == true;
    private static MainMenu? Main => MainMenu.Instance; // the game's own singleton
    /// <summary>Whatever part of the menu takes the keys now.</summary>
    public static IControllerInputHandler? Listener => IsOpen ? Main?.inputHandler : null;
    private static bool Lit(MonoBehaviour? b) => b != null && b.gameObject.activeInHierarchy;
    private static bool _toldNoSave;
    public bool IsActive(string scene)
    {
        if (!IsOpen) _toldNoSave = false;
        if ((Lit(_card) && _card!.IsHighlighted) || (Lit(_section) && _section!.IsHighlighted)) return true;
        // back from a screen inside a section: the section's card is the choice again, but the game does not light it anew
        if (Listener?.TryCast<SubMenu>() is not { } s || !s.IsListening() || s.buttonList?.Current()?.TryCast<TopMenuCard>() is not { } back || !Lit(back)) return false;
        _section = back; _card = null; return true;
    }
    /// <summary>In the skills screen the lower tray can have nothing to offer. While choosing there no card lights up at all; before
    /// that, confirming a skill does nothing, so the skill's details say why.</summary>
    private static string? EmptyTray(bool choosing = true)
    {
        if (Time.frameCount - _looked >= 10) { _looked = Time.frameCount; _skills = Object.FindObjectOfType<FormationSkillDetailView>(); }
        if (_skills == null || _skills.IsChangeView != choosing || (choosing ? _skills.skillButtonList?.Length() ?? 0 : Spare()) > 0) return null;
        var title = TextCleaner.Clean(_skills.changeSkillTitle?.textComponent?.text); return title.Length == 0 ? null : ModEntry.Text.Get("menu.empty", "name", title);
    }
    private static FormationSkillDetailView? _skills; private static int _looked = -100;
    /// <summary>Skills that are known but not in use. The screen's own list holds both kinds.</summary>
    private static int Spare() => (_skills!.skillCards?.Count ?? 0) - (_skills.skillButtonList?.Length() ?? 0);

    /// <summary>Lists with nothing in them show one card that says so and light nothing.</summary>
    private static string? EmptyList()
    {
        if (Listener is not { } l) return null;
        if (l.TryCast<PlayerCardGenericView>() is { IsEmpty: true } v) return CardText.Sentences(CardText.Read(v.emptyCard?.GetCardContainer())) is { Length: > 0 } t ? t : null;
        if (l.TryCast<FormationPassiveSkillMenu>() is not { buttonList: { HasSelectableCards: false } } p || p.characterCards == null) return null;
        var all = new List<string>(); for (var i = 0; i < p.characterCards.Count; i++) all.Add($"{PartyStatus.Name(p.characterCards[i])}: {string.Join(", ", Under(p.characterCards[i]))}"); // nobody has learnt one
        return CardText.Sentences(all);
    }

    /// <summary>The cards fanned out under a portrait: skills, traits or what is worn.</summary>
    private static List<string> Under(MenuCard3DCharacter who)
    {
        var r = new List<string>(); void Add(GameObject? card) { if (CardText.Title(card) is { Length: > 0 } t) r.Add(t); }
        int At(Il2CppSystem.Collections.Generic.List<MenuCard3DCharacter>? l) { for (var i = 0; l != null && i < l.Count; i++) if (l[i]?.Pointer == who.Pointer) return i; return -1; }
        if (Listener?.TryCast<FormationSkillMenu>() is { } s && At(s.characterCards) is >= 0 and var a && a < s.skillCardContainers?.Count) { var c = s.skillCardContainers[a].GetSkillCards(); for (var i = 0; i < c?.Count; i++) Add(c[i]?.GetCardContainer()); }
#if !ISLE
        else if (Listener?.TryCast<FormationCollectSkillMenu>() is { } m && At(m.characterCards) is >= 0 and var f && f < m.collectSkillCardContainers?.Count) { var c = m.collectSkillCardContainers[f].GetSkillCards(); for (var i = 0; i < c?.Count; i++) Add(c[i]?.GetCardContainer()); }
#endif
        else if (Listener?.TryCast<FormationEquipMenu>() is { } e && At(e.characterCards) is >= 0 and var b && b < e.equipCardContainers?.Count) { var c = e.equipCardContainers[b].GetCards(); for (var i = 0; i < c?.Count; i++) Add(c[i]?.GetCardContainer()); }
        else if (Listener?.TryCast<FormationPassiveSkillMenu>() is { } p && At(p.characterCards) is >= 0 and var d && d < p.skillCardContainers?.Count)
        {
            var c = p.skillCardContainers[d]; var cards = c.GetSkillCards(); for (var i = 0; i < cards?.Count; i++) Add(cards[i]?.GetCardContainer());
            if (r.Count == 0) Add(c.GetEmptyCard()?.GetCardContainer());
        }
        return r;
    }

    /// <summary>Where confirming changes the same card's meaning: worn or offered, picked up or not.</summary>
    private static string Step() => Listener is not { } l ? "" : l.TryCast<FormationEquipDetailView>() is { } e ? (e.IsChangeView ? "offered" : "worn") + Title()
        : _card != null && l.TryCast<FormationPartyMenu>() is { } p ? p.currentState.ToString() : Tray(l) + (InUse(l).Held >= 0 ? "*" : "");
    /// <summary>The skills in use lie above, all the others below: the name of the tray the choice is in.</summary>
    private static string Tray(IControllerInputHandler l)
    {
        var plate = l.TryCast<FormationSkillDetailView>() is { } s ? s.IsChangeView ? s.changeSkillTitle : s.currentSkillTitle : null;
#if !ISLE
        if (l.TryCast<FormationCollectSkillDetailView>() is { } c) plate = c.IsChangeView ? c.changeSkillTitle : c.currentSkillTitle;
#endif
        return TextCleaner.Clean(plate?.textComponent?.text);
    }
    private static string _tray = "";
    /// <summary>The upper tray with the skills in use, the one picked up there for a swap (or -1), and whether the choice is below.</summary>
    private static (Il2CppUIFramework.CircularButtonList? List, int Held, bool Below) InUse(IControllerInputHandler l)
    {
        if (l.TryCast<FormationSkillDetailView>() is { } s) return (s.skillButtonList, s.selectedSetSkillCardIndex, s.IsChangeView);
#if !ISLE
        if (l.TryCast<FormationCollectSkillDetailView>() is { } c) return (c.skillButtonList, c.selectedSetSkillCardIndex, c.IsChangeView);
#endif
        return (null, -1, false);
    }
    private static string Title() => CardText.Title(_card?.GetCard()?.GetCardContainer());

    /// <summary>Once somebody is picked up, a second cursor looks for the other half of the swap, but the game keeps lighting the first.</summary>
    private static bool SecondCursor()
    {
        if (Listener is { } now && InUse(now) is { List: { } top } used)
        {
            if (used.Held < 0) { _picked = default; return true; }
            var first = top.GetButton(used.Held)?.TryCast<MenuCardButton>(); if (first == null) return false;
            if (_picked == default) { _picked = first.Pointer; _told = false; _who = CardText.Title(first.GetCard()?.GetCardContainer()); }
            if (first.Pointer != _picked) return false; // the two are just changing places
            if (!used.Below) _card = top.Current()?.TryCast<MenuCardButton>() ?? first;
            return true;
        }
        if (Listener?.TryCast<FormationPartyMenu>() is not { } p) { _picked = default; return true; }
        var held = p.selectedMainCharaCardIndex >= 0 ? Button(p.buttonList, p.selectedMainCharaCardIndex) : p.currentState.ToString() == "SELECTED_SUB_CHARA" ? p.changePartyList?.Current()?.TryCast<MenuCardButton>() : null;
        if (held == null) { _picked = default; return p.selectedMainCharaCardIndex < 0; }
        if (_picked == default) { _picked = held.Pointer; _told = false; _who = held.GetCard()?.TryCast<MenuCard3DCharacter>() is { } c ? PartyStatus.Name(c) : ""; }
        if (held.Pointer != _picked) return false; // the two are just changing places
        _card = held;
        foreach (var l in new[] { p.changePartyList, p.buttonList })
            for (var i = 0; i < (l?.Length() ?? 0); i++) if (Button(l, i) is { } b && b.Pointer != _picked && b.IsHighlighted) _card = b;
        return true;
    }
    private static MenuCardButton? Button(ConditionalList? l, int i) => l == null || i >= l.Length() ? null : l.GetButton(i)?.TryCast<MenuCardButton>();
    private static System.IntPtr _picked, _row; private static bool _told; private static string _who = "";

    /// <summary>The order of the party is what this screen is for, so the place is part of the line.</summary>
    private static string InParty(FormationPartyMenu p, string name, FocusReadout r)
    {
        var reserve = (p.changePartyList?.Length() ?? 0) > 0; if (!reserve) _row = default;
        foreach (var (l, title) in new[] { (p.buttonList, p.currentPartyTitle), (p.changePartyList, p.changePartyTitle) })
            for (var i = 0; i < (l?.Length() ?? 0); i++)
                if (Button(l, i)?.Pointer == _card!.Pointer)
                {
                    name += ", " + ModEntry.Text.Get("position", "n", i + 1, "total", l!.Length()); var row = TextCleaner.Clean(title?.textComponent?.text); r.Add(row);
                    if (reserve && l.Pointer != _row && row.Length > 0 && (_picked == default || _told)) { _row = l.Pointer; name = row + ". " + name; } // those in front above, the reserve below
                }
        if (_picked == default) return name;
        if (_picked == _card!.Pointer) return ModEntry.Text.Get("option.in_use", "name", name);
        if (_told) return name;
        _told = true; return ModEntry.Text.Get("party.swap", "picked", _who, "name", name);
    }

    public string? FocusKey() => !SecondCursor() ? null : EmptyList() ?? EmptyTray() ?? Step() + (_card != null ? _card.Pointer : _section != null ? _section.Pointer : default);

    public FocusReadout? ReadFocus()
    {
        if ((EmptyList() ?? EmptyTray()) is { } empty) return new FocusReadout(empty);
        var shown = _card != null ? _card.GetCard()?.GetCardContainer() ?? _card.gameObject : _section!.GetContainer() ?? _section.gameObject;
        var lines = CardText.Read(shown);
        if (_card?.GetCard()?.TryCast<MenuCard3DCharacter>() is { } who) { lines.Insert(0, PartyStatus.Name(who)); lines.AddRange(Under(who)); lines.AddRange(PartyStatus.Lines(who)); } // a portrait
        if (Listener?.TryCast<Collection>() is { } album)
        {
            if (lines.Count == 0 && _card?.GetCard() is { } picture) lines = ItemReader.Picture(picture.GetCardMstId());
            lines.Add(TextCleaner.Clean(album.cardCollectedLabel?.namePlate?.textComponent?.text)); // "My cards 3/40"
            if (TextCleaner.Clean(album.pageLabel?.namePlate?.textComponent?.text) is { Length: > 0 } page) lines.Add(ModEntry.Text.Get("menu.page", "value", page));
        }
        if (lines.Count == 0 || lines[0].Length == 0) return null;
        var said = lines[0];
        if (_card?.GetCard() is { } shape && CardText.Stars(shape.GetCardMstId()) is { Length: > 0 } stars) said += ", " + stars;
#if !ISLE
        if (Listener?.TryCast<FormationCollectSkillDetailView>() is { IsChangeView: true } skills && _card?.GetCard()?.TryCast<MenuCard3DSkill>() is { } skill && skills.GetEquipedCharacter(skill.SkillId)?.GetName() is { Length: > 0 } user)
            said += ", " + ModEntry.Text.Get("item.used_by", "name", TextCleaner.Clean(user)); // the small portrait on the card
#endif
        if (_picked != default && _card != null && Listener is { } at && InUse(at).List != null)
            if (_card.Pointer == _picked) said = ModEntry.Text.Get("option.in_use", "name", said); else if (!_told) { _told = true; said = ModEntry.Text.Get("party.swap", "picked", _who, "name", said); }
        var tray = Listener is { } now ? Tray(now) : ""; if (tray != _tray && tray.Length > 0) said = CardText.Sentences(new[] { tray, said }); _tray = tray;
        if (Listener?.TryCast<FormationEquipDetailView>() is { } gear)
        {
            if (_card?.GetCard()?.TryCast<MenuCard3DItem>() is { } piece && piece.ItemId == MenuCard3DItem.EQUIP_NONE_UNIQUE_ID) said = CardText.Sentences(lines); // "Weapons. Nothing equipped."
            if (PartyStatus.Slip(gear.equipMemo, changesOnly: true) is { Count: > 0 } change) said = CardText.Sentences(new[] { said, string.Join(", ", change) }); // what the portrait would gain or lose
            if (gear.characterCard is { } wearer) lines.Add(PartyStatus.Name(wearer) + ": " + string.Join(", ", PartyStatus.Slip(gear.equipMemo)));
        }
        // where the story forbids saving, the card with the data lies in the dark and the selection jumps over it
        var closed = _section != null && GameScenes.Active?.TryCast<FieldScene3D>() != null && !PlayerLog.Instance().isAllowSave ? ModEntry.Text.Get("menu.no_save") : null;
        if (closed != null) { if (!_toldNoSave) said = CardText.Sentences(new[] { said, closed }); else lines.Add(closed); _toldNoSave = true; }
        var more = new FocusReadout(""); if (_card != null && Listener?.TryCast<FormationPartyMenu>() is { } party) said = InParty(party, said, more);
        var r = new FocusReadout(said); for (var i = 1; i < lines.Count; i++) r.Add(lines[i]);
        more.Details.ForEach(l => r.Add(l));
        if (EmptyTray(choosing: false) is { } nothing) r.Add(nothing);
        return r;
    }
}
