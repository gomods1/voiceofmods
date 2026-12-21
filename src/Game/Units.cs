using Il2CppCardAnalogica;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>Words for a fighter, from the game's own numbers.</summary>
internal static class Units
{
    /// <summary>The game's name; enemies that share one are numbered from left to right (not the cards that are only parts of a giant).</summary>
    public static string Name(BattleUnit u)
    {
        var name = TextCleaner.Clean(u.GetUnitName() ?? ""); if (u.IsPlayer()) return name;
        var all = BattlePartyManager.Instance()?.MonsterParty?.GetUnitList(false); int same = 0, place = 0;
        for (var i = 0; all != null && i < all.Count; i++)
            if (TextCleaner.Clean(all[i].GetUnitName() ?? "") == name && !all[i].IsOrnament) { same++; if (all[i].Pointer == u.Pointer) place = same; }
        return same > 1 && place > 0 ? $"{name} {place}" : name;
    }
    public static string PlainName(BattleUnit u) => TextCleaner.Clean(u.GetUnitName() ?? "");

    public static FocusReadout Describe(BattleUnit u)
    {
        var t = ModEntry.Text;
        var r = new FocusReadout(t.Get(u.IsDead ? "battle.unit_down" : "battle.unit", "name", Name(u), "hp", u.GetCurrentHp(), "max", u.GetTotalHp()));
        return r.Add(Conditions(u)).Add(t.Get("battle.attack", "value", u.GetTotalAtk())).Add(t.Get("battle.defense", "value", u.GetTotalDef()))
            .Add(Pictures.Describe(u.GetCardMst()) is { } seen ? t.Get("story.picture", "text", seen) : "");
    }

    /// <summary>The game's own words for conditions and boosts; empty when there are none.</summary>
    public static string Conditions(BattleUnit u)
    {
        var bad = u.IsBadState() ? TextCleaner.Clean(u.GetBadStateText() ?? "") : ""; var good = u.IsBuff() ? TextCleaner.Clean(u.GetBuffText() ?? "") : "";
        return bad.Length > 0 && good.Length > 0 ? bad + ". " + good : bad + good;
    }

    public static string Line(BattleUnit u) { var r = Describe(u); return string.Join(", ", new[] { r.Summary }) + (r.Details.Count > 0 ? ". " + string.Join(". ", r.Details) : ""); }
}
