using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.Screens;

/// <summary>Shops: the goods (or the player's own things), the characters an equipment card is held against, the question with its
/// answers and what the shopkeeper says. The last two can change while the same answer stays lit (one more, one less).</summary>
internal sealed class ShopReader : IScreenReader
{
    public string Id => "shop";
    private ShopView? _view; private string _message = "", _focus = "", _money = "";

    public bool IsActive(string scene)
    {
        _view = null; var all = GameScenes.Active?.viewList;
        // a shop that was closed stays in the list, its menu at Exit: the open one is the newest
        for (var i = (all?.Count ?? 0) - 1; i >= 0 && _view == null; i--) if (all![i]?.TryCast<ShopView>() is { activeMenu: not null } v && Status(v) != "Exit") _view = v;
        if (_view != null) return true;
        _message = _focus = _money = ""; _shown = null; return false;
    }

    private static string Status(ShopView v) => v.activeMenu.TryCast<ShopMenuBuy>()?.status.ToString() ?? v.activeMenu.TryCast<ShopMenuSell>()?.status.ToString() ?? "";

    private (string State, ShopSlideList? List, ShopChoicesCardList? Choices) Now()
    {
        if (_view!.activeMenu.TryCast<ShopMenuBuy>() is { } b)
            return b.status.ToString() switch
            {
                "SelectItem" => ("goods", b.buySlide, null),
                "CharacterEquipDisp" or "SelectEquipCharacter" => ("party", b.partySlide, null),
                "SelectConfItemMain" or "SelectConfEquip" or "NoMoney" or "NoItemFrame" or "NoEquipFrame" => ("ask", null, b.choicesList),
                _ => ("", null, null),
            };
        if (_view.activeMenu.TryCast<ShopMenuSell>() is { } s)
            return s.status.ToString() switch
            {
                "CategoryConf" => ("kind", null, s.choicesList), "SellSelect" => ("own", s.sellSlide, null), "SellConf" or "SellNotHaveItem" or "SellNotHaveEquip" => ("ask", null, s.choicesList), _ => ("", null, null),
            };
        return ("", null, null);
    }

    /// <summary>The card with the question or the shopkeeper's words, as long as it lies on the table.</summary>
    private string Message()
    {
        var l = _view!.activeMenu.messageList; var n = l?.Count ?? 0; if (n == 0) return "";
        return CardText.Sentences(CardText.Read(l!.Get(n - 1)?.BaseObject));
    }

    private static List<string> Info(ShopInfoCard? c) => c?.infoCard == null ? new() : CardText.Read(c.infoCard.gameObject);
    /// <summary>Gold, items and equipment carried: three small cards that are always in view.</summary>
    private IEnumerable<string> Purse() => new[] { Info(_view!.shopMoneyNumCard), Info(_view.shopItemNumCard), Info(_view.shopEquipNumCard) }.Where(l => l.Count > 0).Select(l => string.Join(" ", l));

#if DEV
    /// <summary>For the tests: how many articles lie in the list that is open now.</summary>
    internal static int Articles;
#endif
    private static int Lit(ShopChoicesCardList c) => c.choicesCtrl?.NowSelectIndex ?? -1;
    private static int Count(ShopChoicesCardList c) => c.cardObjList?.Count ?? 0;

    /// <summary>The game counts the gold down while the card "you have bought" already lies there: the details follow, nothing is said again.</summary>
    private FocusReadout? _shown; private List<string> _purse = new(); private float _looked, _unlit; private bool _sold;
    private void FollowPurse()
    {
        if (_shown == null || Time.unscaledTime - _looked < 0.25f) return;
        _looked = Time.unscaledTime; var now = Purse().ToList(); if (now.Count != _purse.Count || now.SequenceEqual(_purse)) return;
        for (var i = 0; i < now.Count; i++) { var at = _shown.Details.LastIndexOf(_purse[i]); if (at >= 0) _shown.Details[at] = now[i]; }
        _purse = now; ModEntry.Buffers.RefreshFocus(_shown);
    }

    public string? FocusKey()
    {
        FollowPurse(); var (state, list, choices) = Now(); var m = Message(); if (state.Length == 0 && m.Length == 0) return null;
        // nothing is lit: the cards are still being dealt, or, after a sale, the lit one is gone and the game waits for an arrow
        if (state is "kind" or "goods") _sold = false; else if (state == "ask") _sold = true;
        var told = m.Length == 0 || m == _message; // the words about the sale stay in the list after the card is gone
        if (list == null || list.GetNowSelectCard() != null || !told) _unlit = Time.unscaledTime;
        else if (Unlit(state, list)) return Time.unscaledTime - _unlit > 1 ? state + ":unlit" : null;
        else if (m.Length == 0) return null;
        if (list != null && list.GetNowSelectCard() == null) list = null;
        return $"{state}:{(list != null ? list.GetNowSelectCard().Pointer.ToInt64() : choices != null ? Lit(choices) : -2)}:{m}";
    }

    private bool Unlit(string state, ShopSlideList? list) => state == "own" && _sold && list != null && list.targetObjs.Count > 0 && list.GetNowSelectCard() == null;

    public FocusReadout? ReadFocus()
    {
        var t = ModEntry.Text; var (state, list, choices) = Now(); var said = new List<string>(); var details = new List<string>(); var focus = ""; var position = "";
        if (list?.GetNowSelectCard()?.TryCast<ShopCharacterCard>() is { } who) { focus = Fit(who); position = t.Get("position", "n", list.GetSelectIdx() + 1, "total", list.targetObjs.Count); }
        else if (list?.GetNowSelectCard() is { } card)
        {
            var lines = CardText.Read(card.BaseObject); if (lines.Count == 0) return null;
            var price = Price(card); lines.Remove(price);
            focus = lines[0] + (price.Length > 0 && state != "party" ? ", " + price : ""); if (!card.IsChooseable) focus = t.Get("item.unavailable", "name", focus);
#if DEV
            Articles = list.targetObjs.Count;
#endif
            details = lines.Skip(1).ToList(); if (state == "goods") details.AddRange(Fits()); position = t.Get("position", "n", list.selectPage * list.OnePageObjMaxCnt() + list.GetSelectIdx() + 1, "total", list.targetObjs.Count);
        }
        else if (choices != null && Count(choices) is var n and > 0)
        {
            var i = Lit(choices); focus = n == 1 ? CardText.Title(choices.cardObjList[0].BaseObject) : i < 0 || i >= n ? t.Get("choice.open", "count", n) : CardText.Title(choices.cardObjList[i].BaseObject);
            if (i >= 0) position = t.Get("position", "n", i + 1, "total", n);
        }
        else if (Unlit(state, list)) focus = t.Get("shop.unlit", "count", list!.targetObjs.Count);
        var message = Message(); if (message.Length > 0 && message != _message) said.Add(message); _message = message;
        var at = state + "|" + position; if (focus.Length > 0 && (at != _focus || said.Count == 0)) said.Add(focus); _focus = at;
        var purse = Purse().ToList(); var money = purse.FirstOrDefault() ?? "";
        if (money.Length > 0 && money != _money && state is "goods" or "own" or "kind") { said.Insert(0, CardText.Sentences(new[] { money })); _money = money; } // on entering, and when it has changed
        if (said.Count == 0) return null;
        var r = new FocusReadout(string.Join(" ", said)); details.ForEach(l => r.Add(l)); if (position.Length > 0) r.Add(position); purse.ForEach(l => r.Add(l));
        _shown = r; _purse = purse; return r;
    }

    /// <summary>The slips under the party: what the lit piece of equipment would change for each character.</summary>
    private IEnumerable<string> Fits()
    {
        var l = _view!.activeMenu.TryCast<ShopMenuBuy>()?.partySlide?.targetObjs;
        for (var i = 0; l != null && i < l.Count; i++) if (l[i]?.TryCast<ShopCharacterCard>() is { } c && c.memoCtrl?.IsActive() == true) yield return Fit(c);
    }
    private static string Fit(ShopCharacterCard c)
    {
        var name = TextCleaner.Clean(c.CharaInfo?.GetName()); var m = c.memoCtrl; if (m == null) return name;
        // the label on the portrait, "equipped"; somebody who cannot wear it is only darkened, but the game has words for that as well
        var state = c.equipDispState.ToString(); var p = m.planeMemo; var key = state == "Equipped" ? p?.equippedTextKey : state == "Not" ? p?.notEquipableTextKey : null;
        var said = new List<string>(); if (!string.IsNullOrEmpty(key)) said.Add(TextCleaner.Clean(TextManager.Instance().Get(key)));
        if (state != "Not") said.AddRange(PartyStatus.Slip(m.equipMemo));
        said.RemoveAll(x => x.Length == 0); return said.Count == 0 ? name : name + ": " + string.Join(", ", said);
    }

    private static string Price(ShopCard card)
    {
        foreach (var x in card.BaseObject.GetComponentsInChildren<Il2CppTMPro.TMP_Text>(false))
            if (x.name == "MemoText" && x.transform.parent.name == "PriceMemo") return TextCleaner.Clean(x.text);
        return "";
    }
}
