using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.CardTable;

/// <summary>Words for the things on the card game's table: playing cards, sets, players, and whatever else lies there as a card.</summary>
internal static class TableWords
{
    /// <summary>The game writes A, J, Q and K on the card; a joker has the number 0.</summary>
    public static string Card(CMG_PlayingCardInfo c)
    {
        var t = ModEntry.Text; if (c.Number == CMG_PlayingCard.JokerNumber) return t.Get("table.joker");
        var number = c.Number switch { 1 => t.Get("table.ace"), 11 => t.Get("table.jack"), 12 => t.Get("table.queen"), 13 => t.Get("table.king"), _ => c.Number.ToString() };
        var suit = c.Suit switch { 1 => "table.spades", 2 => "table.hearts", 3 => "table.diamonds", 4 => "table.clubs", _ => "" }; // CMG_CardSuit, the same in all three games
        return suit.Length == 0 ? number : t.Get("table.card", "number", number, "suit", t.Get(suit));
    }

    /// <summary>What the card does when it is part of a set, as written on it; empty for most cards.</summary>
    public static string Skill(CMG_PlayingCardInfo c) => Skill(c.Mst);
    private static string Skill(CMG_PlayingCardMst? c) =>
        c?.MultiSkillMstID is > 0 and var id && CMG_SkillMstList.Instance()?.Get(id)?.TryCast<CMG_SkillMst>() is { } s ? TextCleaner.Clean(s.Message) : "";

    public static string SetCards(CMG_CardSetInfo s) => ModEntry.Text.Get(s.CardCombiType == CMG_CardSetInfo.CombiType.Run ? "table.run_cards" : "table.pair_cards", "cards", Cards(s.CardList));
    /// <summary>What the set sets off: a card's effect needs either equal cards or a run, and equal cards have the same one.</summary>
    public static List<string> SetSkills(CMG_CardSetInfo s)
    {
        var need = s.CardCombiType == CMG_CardSetInfo.CombiType.Run ? "CardSetTypeRun" : "CardSetTypePair"; // the numbers of these names are not to be trusted across the games
        return List(s.CardList).Where(c => c.Mst?.MultiSkillTerm.ToString() == need).Select(Skill).Where(k => k.Length > 0).Distinct().ToList();
    }
    /// <summary>The heading over a card's effect: when it works.</summary>
    private static string SkillKind(CMG_PlayingCardInfo c) => c.Mst?.CardNameTextID is > 0 and var id ? TextCleaner.Clean(TextManager.Instance()?.CategoryGet(TextManager.Category.CardName, id, null)) : "";
    public static string Set(CMG_CardSetInfo s) => ModEntry.Text.Get(s.CardCombiType == CMG_CardSetInfo.CombiType.Run ? "table.run" : "table.pair", "cards", Cards(s.CardList), "points", s.GetScore());
    public static string Cards(Il2CppSystem.Collections.Generic.List<CMG_PlayingCardInfo> l) => string.Join(", ", List(l).Select(Card));
    public static List<CMG_PlayingCardInfo> List(Il2CppSystem.Collections.Generic.List<CMG_PlayingCardInfo>? l)
    { var r = new List<CMG_PlayingCardInfo>(); for (var i = 0; l != null && i < l.Count; i++) if (l[i] != null) r.Add(l[i]); return r; }

    public static string Name(CMG_GamePlayerInfo p) => TextCleaner.Clean(p.Name ?? "");

    /// <summary>A lasting effect on a player, in the words of the card that caused it.</summary>
    public static List<string> Effects(CMG_GamePlayerInfo p)
    {
        var r = new List<string>(); var l = p.BuffManager?.buffList;
        for (var i = 0; l != null && i < l.Count; i++)
        {
            if (l[i] is not { } b) continue; var s = Skill(b.OrgPlayingMst);
#if !ISLE // there only cards can cause one
            if (s.Length == 0) s = TextCleaner.Clean(b.OrgSkillMst?.Message);
#endif
            if (s.Length > 0) r.Add(s);
        }
        return r;
    }

    public static FocusReadout Player(CMG_GamePlayerInfo p)
    {
        var t = ModEntry.Text; var sets = p.CardSetList; var r = new FocusReadout(t.Get("table.player", "name", Name(p), "points", p.GetCardSetScore()));
        for (var i = 0; sets != null && i < sets.Count; i++) r.Add(Set(sets[i]));
        r.Add(t.Get("table.holds", "cards", p.PlayingCardList.Count == 0 ? t.Get("table.none") : Cards(p.PlayingCardList))); // every hand lies face up
        foreach (var e in Effects(p)) r.Add(t.Get("table.effect", "text", e));
        return r;
    }

    /// <summary>Any card object of the table, from its data; from the text on it when the kind is not known.</summary>
    public static FocusReadout? Describe(CMG_CardObjectBase? card)
    {
        if (card == null) return null; var info = card.targetInfo;
        if (info?.TryCast<CMG_PlayingCardInfo>() is { } c) return new FocusReadout(Card(c)).Add(Skill(c) is { Length: > 0 } text && SkillKind(c) is { Length: > 0 } kind ? CardText.Sentences(new[] { kind, text }) : Skill(c));
        if (info?.TryCast<CMG_CardSetInfo>() is { } s)
        {
            var r = new FocusReadout(Set(s)); SetSkills(s).ForEach(k => r.Add(k));
            return r;
        }
        if (info?.TryCast<CMG_PlayerCardInfo>()?.GamePlayerInfo is { } p) return Player(p);
        if (info?.TryCast<CMG_TextCardInfo>() is { } x2) return Titled(x2.TitleText, x2.MainText);
        if (info?.TryCast<CMG_EventCardInfo>() is { } e) return Titled(e.TitleText, e.DescText);
        var lines = CardText.Read(card.gameObject); if (lines.Count == 0) return null;
        var f = new FocusReadout(lines[0]); lines.Skip(1).ToList().ForEach(l => f.Add(l)); return f;
    }

    /// <summary>One line for a card that is laid down for reading.</summary>
    public static string Aloud(CMG_CardObjectBase card)
    {
        if (Describe(card) is not { } r) return "";
        var first = card.targetInfo?.TryCast<CMG_CardSetInfo>() is { } s ? SetCards(s) : r.Summary; // the message beside a set gives its points
        return CardText.Sentences(new[] { first }.Concat(r.Details));
    }

    private static FocusReadout? Titled(string? title, string? text)
    {
        string a = TextCleaner.Clean(title), b = TextCleaner.Clean(text); if (a.Length + b.Length == 0) return null;
        return a.Length == 0 ? new FocusReadout(b) : new FocusReadout(a).Add(b);
    }
}
