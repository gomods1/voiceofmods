#if DEV
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Il2CppCardAnalogica;
namespace VoiceOfCards.Game.Dev;

/// <summary>Test commands around fights: a list of all of them with the event cards the game master may lay, and a way to meet a certain one.</summary>
internal static class Fights
{
    private static int _group; private static bool _patched;
    /// <summary>The next fight, whatever brings it, is against this group (use it with `encounter`).</summary>
    public static string Next(string arg, HarmonyLib.Harmony h)
    {
        if (MonsterGroupMstList.Instance()?.Get(_group = int.Parse(arg)) == null) { _group = 0; return "no such group"; }
        if (!_patched) _patched = Hooks.Patcher.Try(h, typeof(EventCmdBattle), nameof(EventCmdBattle.DoCommand), prefix: BeforeBattle);
        return Names(_group);
    }
    private static void BeforeBattle(EventCmdBattle __instance)
    {
        if (_group == 0 || __instance.status != EventCmdBattle.Status.StatusInit) return;
        __instance.monsterGroupID = _group; __instance.gmEventGroupNum = 0; _group = 0;
    }
    private static string Names(int group)
    {
        var l = MonsterGroupMemberMstList.Instance().GetList(group); var names = new List<string>();
        for (var i = 0; l != null && i < l.Count; i++) names.Add((l[i].EntryType == MonsterGroupMemberMst.Entry.MediumBoss ? "*" : "") + (MonsterMstList.Instance().Get(l[i].MonsterMstID)?.TryCast<MonsterMst>() is { } m ? $"{BattleWatcher.CardName(m.CardMstID)} {m.Hp}" : "?"));
        return string.Join(", ", names);
    }
    /// <summary>file: one line per group: number, monsters with their life (* boss), event cards with when, how likely and what they say.</summary>
    public static string List(string file)
    {
        var b = new StringBuilder("group\tgm\tmonsters\tcards\n"); var e = MonsterGroupMstList.Instance().dict.GetEnumerator(); var n = 0; var text = TextManager.Instance();
        while (e.MoveNext())
        {
            if (e.Current.Value?.TryCast<MonsterGroupMst>() is not { } g) continue;
            var l = g.GmEventGroupNum > 0 ? BattleGMEventLotteryMstList.Instance().GetList(g.GmEventGroupNum) : null; var cards = new List<string>();
            for (var i = 0; l != null && i < l.Count; i++)
            {
                if (BattleGMEventMstList.Instance().Get(l[i].GmEventID)?.TryCast<BattleGMEventMst>() is not { } ev) continue;
                var card = CardMstList.Instance().Get(ev.CardMstID)?.TryCast<CardMst>(); var said = card == null ? "" : BattleWatcher.CardName(ev.CardMstID) + ": " + text.CategoryGet(TextManager.Category.CardDesc, card.CardDescTextID, null)?.Replace("\r", "").Replace("\n", " ");
                cards.Add($"{l[i].GmEventID} {l[i].EventTiming} p={l[i].Probability} max={l[i].MaxCount} cond={l[i].CondType} voice={ev.VoiceID} card={ev.CardMstID} {said}");
            }
            b.Append($"{g.MonsterGroupID}\t{g.GmEventGroupNum}\t{Names(g.MonsterGroupID)}\t{string.Join(" | ", cards)}\n"); n++;
        }
        File.WriteAllText(file, b.ToString()); return $"{n} fights";
    }
}
#endif
