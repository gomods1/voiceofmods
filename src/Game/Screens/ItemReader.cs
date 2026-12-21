using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using Il2CppTMPro;
using Il2CppUIFramework;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.Screens;

/// <summary>What can be done with a card of the menu ("use, examine, throw away"), the question that may follow ("on whom?"), and a card
/// held up to be examined. Each of these screens keeps its answers in a list of its own and lights them without the menu's knowledge.</summary>
internal sealed class ItemReader : IScreenReader
{
    public string Id => "item";
    private IntPtr _view, _asked;
    private LinearButtonList? _list; private SaveButtonList? _answers; private DescriptionCard? _about; private InformationCard? _question; private CharacterEquipInfo? _wearers; private List<string>? _shown; private bool _busy;

    public bool IsActive(string scene)
    {
        _list = null; _answers = null; _about = null; _question = null; _wearers = null; _shown = null; _busy = false;
        if (MenuReader.Listener is not { } l) { _asked = default; _hp.Clear(); return false; }
        if (l.TryCast<ItemEventHandler>() is { } h) (_view, _list, _busy, _wearers) = (h.Pointer, h.buttonList, h.IsAnimating, h.equipInfo);
        else if (l.TryCast<ItemEventConsume>() is { } c) (_view, _list, _busy, _question) = (c.Pointer, c.buttonList, c.IsAnimating, c.questionCard);
        else if (l.TryCast<ItemEventDiscard>() is { } d) (_view, _list, _busy, _question) = (d.Pointer, d.buttonList, d.IsAnimating, d.questionCard);
        else if (l.TryCast<ItemEventEscape>() is { } e) (_view, _list, _busy, _question) = (e.Pointer, e.buttonList, e.IsAnimating, e.questionCard);
#if !ISLE
        else if (l.TryCast<FormationCollectSkillCheckView>() is { } q) (_view, _answers, _about, _busy) = (q.Pointer, q.buttons, q.desc, !q.isListening);
        else if (l.TryCast<ItemEventConsumeRangeAll>() is { } a) (_view, _list, _busy, _question) = (a.Pointer, a.buttonList, a.IsAnimating, a.questionCard);
#endif
        else if (l.TryCast<CardViewer>() is { } v) (_view, _busy, _shown) = (v.Pointer, !v.isListening, CardText.Read(v.card?.GetCardContainer()) is { Count: > 0 } written ? written : v.card is { } bare ? Picture(bare.GetCardMstId()) : new());
        else if (l.TryCast<CardViewHandler>() is { } w) (_view, _busy, _shown) = (w.Pointer, !w.isListening, w.currentCard is { } big ? Picture(big.CardMstId) : new());
        else if (l.TryCast<CollectionEventHandler>() is { } s) (_view, _busy, _shown) = (s.Pointer, s.IsAnimating, Story(s));
        else { _asked = default; _hp.Clear(); return false; }
        if (_question == null && _about == null) _asked = default;
        if (l.TryCast<ItemEventConsume>() is { } one) Healed(one.characterCards);
#if !ISLE
        else if (l.TryCast<ItemEventConsumeRangeAll>() is { } all) Healed(all.characterCards);
#endif
        else _hp.Clear();
        return true;
    }

    /// <summary>A card of the collection: what its picture shows, the story card beside it (turned: the story on the back), or the notice that
    /// the back is still locked.</summary>
    private static List<string> Story(CollectionEventHandler s)
    {
        if (s.isDisplayingMessage && CardText.Read(s.infoCard?.gameObject) is { Count: > 0 } notice) return notice;
        // a story card carries the text of both its sides, the locked one too: only the side that shows may be read
        var story = new List<string>(); var stack = s.cardStoryStack; var front = true; var card = s.card?.GetCard();
        if (stack?.GetFrontCard() is { } top && top != null)
        {
            front = top.card == null || UnityEngine.Vector3.Dot(top.card.transform.forward, top.transform.forward) > 0; // the stack's own "front" is about the picture beside it
            foreach (var t in front ? new[] { top.frontTitle, top.frontText } : new[] { top.backTitle, top.backText }) if (TextCleaner.Clean(t?.text) is { Length: > 0 } x) story.Add(x);
        }
        var seen = CardText.Read(card?.GetCardContainer()); if (front && card != null) seen.AddRange(Picture(card.GetCardMstId()).Skip(1));
        foreach (var line in seen) if (!story.Contains(line)) story.Add(line);
        return story;
    }

    /// <summary>A card that is only a picture: the name the game has for it, then the description of the picture where there is one.</summary>
    internal static List<string> Picture(int cardId)
    {
        var name = BattleWatcher.CardName(cardId); var seen = CardMstList.Instance()?.Get(cardId)?.TryCast<CardMst>() is { } mst && (name.Length == 0 || Terrain.IsPerson(mst) || Terrain.IsMonster(mst)) ? Pictures.Describe(mst) : null; // some of the isle's treasures are nothing but a big number
        return new[] { name, seen ?? "" }.Where(x => x.Length > 0).DefaultIfEmpty("").ToList();
    }

    /// <summary>The item works while this screen is still open: say what it did to whom.</summary>
    private readonly Dictionary<IntPtr, int> _hp = new();
    private void Healed(Il2CppSystem.Collections.Generic.List<MenuCardButton>? cards)
    {
        for (var i = 0; cards != null && i < cards.Count; i++)
        {
            if (cards[i]?.GetCard()?.TryCast<MenuCard3DStatus>()?.CharacterInfo is not { } who || who.GetStatusInfo() is not { } now) continue;
            if (_hp.TryGetValue(who.Pointer, out var was) && was != now.BaseNowHp)
                ModEntry.Speech.SayEvent(ModEntry.Text.Get("battle.unit", "name", TextCleaner.Clean(who.GetName()), "hp", now.BaseNowHp, "max", who.GetTotalMaxHp()));
            _hp[who.Pointer] = now.BaseNowHp;
        }
    }

    private MenuCardButton? Lit => (_list != null ? _list.Current() : _answers?.Current())?.TryCast<MenuCardButton>() is { } b && b != null ? b : null;

    /// <summary>The text is part of the identity: a healed character or a turned card has something new to say.</summary>
    public string? FocusKey()
    {
        if (_busy) return null;
        if (_shown != null) return _shown.Count == 0 ? null : $"{_view}:{string.Join("|", _shown)}";
        return Lit is { } b ? $"{_view}:{b.Pointer}:{Name(b)}" : null;
    }

    public FocusReadout? ReadFocus()
    {
        if (_shown != null) return new FocusReadout(CardText.Sentences(_shown), _shown.ToArray());
        var b = Lit!; var name = Name(b); if (name.Length == 0) return null;
        var ask = _question != null ? _question.Pointer : _about != null ? _about.Pointer : default;
        if (ask != default && _asked != ask) // told once, before the first answer
        {
            var asked = CardText.Read(_question != null ? _question.gameObject : _about!.gameObject); if (asked.Count == 0) return null;
            _asked = ask; name = CardText.Sentences(asked) + " " + name;
        }
        var r = new FocusReadout(name);
        if (b.GetCard()?.TryCast<MenuCard3DStatus>() is { } who) { r.Add(Number("battle.attack", who.atkField)); r.Add(Number("battle.defense", who.defField)); }
        if (_wearers?.equipCard is { } e && e != null && Wearers(e) is { Length: > 0 } names) r.Add(TextCleaner.Clean(e.textTitle?.text) + ": " + names); // a card with small portraits
        return r.Add(ModEntry.Text.Get("position", "n", (_list?.CurrentIndex ?? _answers!.CurrentIndex) + 1, "total", _list?.Length() ?? _answers!.Buttons.Count));
    }

    private static string Name(MenuCardButton b)
    {
        if (b.GetCard()?.TryCast<MenuCard3DStatus>() is not { } who) return CardText.Title(b.GetCard()?.GetCardContainer());
        var t = ModEntry.Text; var name = TextCleaner.Clean(who.CharacterInfo?.GetName()); var hp = TextCleaner.Clean(who.currentHPField?.text);
        name = hp == "0" ? t.Get("battle.unit_down", "name", name) : t.Get("battle.unit", "name", name, "hp", hp, "max", TextCleaner.Clean(who.maxHPField?.text).TrimStart('/'));
        return who.GetMask()?.IsActive() == true ? t.Get("item.unavailable", "name", name) : name; // dimmed: the item would do nothing
    }
    private static string Number(string key, TextMeshPro? field) => TextCleaner.Clean(field?.text) is { Length: > 0 } v ? ModEntry.Text.Get(key, "value", v) : "";
    private static string Wearers(CharacterEquipCard e)
    {
        var l = e.viewCharaIDList; var names = new List<string>();
        for (var i = 0; l != null && i < l.Count; i++) if (PartyStatus.NameOf(l[i]) is { } n) names.Add(n);
        return string.Join(", ", names);
    }
}
