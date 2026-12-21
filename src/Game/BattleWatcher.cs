using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game;

/// <summary>Tells what happens in a fight: who is there, whose turn it is, what each one does and what it causes. Life and
/// conditions are compared with what was last told, so every cause is covered; hooks only add how a hit landed.</summary>
internal static class BattleWatcher
{
    private sealed class Known { public int Hp, Shown, Still; public bool Dead; public string State = ""; public readonly HashSet<string> Notes = new(); }
    private static readonly Dictionary<IntPtr, Known> All = new();
    private static readonly AnnouncementBuffer Field = ModEntry.Buffers.Register(new AnnouncementBuffer("buffer.battle", startOnTop: false));
    private static string _turn = "", _action = "", _lastError = "";
    private static int _turnOf = -1;
    private static bool _opened, _acted;

    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(BattleUnit), nameof(BattleUnit.DecCurrentHp), prefix: BeforeHit);

    private static void BeforeHit(BattleUnit __instance, bool __3, Il2CppSystem.Collections.Generic.List<BattleHpProcessing.AddEffect> __4) => Hooks.Patcher.Guard("hit", () =>
    {
        if (!All.TryGetValue(__instance.Pointer, out var k)) return;
        if (!__3) k.Notes.Add("battle.miss");
        for (var i = 0; __4 != null && i < __4.Count; i++)
            if (__4[i].ToString() is "Critical" or "Weak" or "Resist" or "Miss") k.Notes.Add("battle." + __4[i].ToString().ToLowerInvariant());
        k.Still = 0;
    });

    public static void Update()
    {
        try
        {
            var s = BattleReader.Scene; var m = s == null ? null : BattlePartyManager.Instance();
            if (s == null || m?.MonsterParty == null || m.PlayerParty == null) { if (_opened || All.Count > 0) { All.Clear(); Field.Clear(); _opened = false; _turn = _action = ""; _turnOf = -1; } return; }
            var units = m.GetAllUnitList(false); var loop = s.sceneState.ToString() == "LoopBattle"; var t = ModEntry.Text;
            if (!_opened)
            {
                if (!loop && !s.sceneState.ToString().StartsWith("StartGMEvent")) return; // a card of the game master may lie on the table before the first turn
                _opened = true; var enemies = m.MonsterParty.GetAliveUnitList(false);
                for (var i = 0; i < units.Count; i++) All[units[i].Pointer] = new Known { Hp = units[i].GetCurrentHp(), Shown = units[i].GetCurrentHp(), Dead = units[i].IsDead, State = Units.Conditions(units[i]) };
                Tell(t.Get("battle.start", "enemies", Names(enemies, Units.PlainName)));
                for (var i = 0; i < enemies.Count; i++) // what a new monster looks like; later it is among the details of the enemy
                    if (enemies[i].GetCardMst() is { } mst && Pictures.Describe(mst) is { } seen && StoryWatcher.FirstTime(mst)) Tell(t.Get("story.picture_of", "name", Units.PlainName(enemies[i]), "text", seen));
            }
            EventCard(s);
            for (var i = 0; i < units.Count; i++) Compare(units[i]);
            if (Time.frameCount % 10 == 0) Field.Set(Lines(m));
            var u = s.activeUnit; if (!loop || u == null) return;
            var turn = $"{u.ManageID}:{u.GetLogActionCount()}";
            if (turn != _turn && u.IsAlive())
            {   // a word from the game master also raises the count: it is a new turn only after another unit, or after acting
                var fresh = u.ManageID != _turnOf || _acted; _turn = turn; _turnOf = u.ManageID; _acted = false;
                if (fresh && u.IsPlayer()) Tell(t.Get("battle.turn", "name", Units.Name(u), "hp", u.GetCurrentHp(), "max", u.GetTotalHp(), "gems", m.PlayerParty.GetTotalEnergyNum()));
            }
            if (s.battleState.ToString() != "DoAction" || u.selectCommandCard == null || _action == turn) return;
            _action = turn; _acted = true; var targets = u.targetList; var card = CardName(u.selectCommandCard.CardMstID);
            var self = targets == null || targets.Count == 0 || (targets.Count == 1 && targets[0].Pointer == u.Pointer);
            if (card.Length == 0) Tell(self ? t.Get("battle.acts", "name", Units.Name(u)) : t.Get("battle.attacks", "name", Units.Name(u), "targets", Names(targets!)));
            else Tell(self ? t.Get("battle.uses", "name", Units.Name(u), "card", card) : t.Get("battle.uses_on", "name", Units.Name(u), "card", card, "targets", Names(targets!)));
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Battle: " + e); _lastError = e.Message; }
    }

    /// <summary>The game master can lay a card on the table that changes the rules of this fight: fire hurts less, say. The details keep showing it.</summary>
    private static void EventCard(BattleScene s)
    {
        var state = s.gmEventState.ToString(); if (state is "Null" or "Exit" || s.gmEventMst is not { } mst) { _event = default; return; }
        if (mst.Pointer == _event || state is "Init" or "VoiceInit" or "PMComponent" or "PMSet") return;
        _event = mst.Pointer; if (CardMstList.Instance()?.Get(mst.CardMstID)?.TryCast<CardMst>() is not { } card) return;
        var text = TextCleaner.Clean(TextManager.Instance().CategoryGet(TextManager.Category.CardDesc, card.CardDescTextID, null) ?? "");
        if (text.Length > 0) Tell(CardText.Sentences(new[] { CardName(mst.CardMstID), text }.Where(l => l.Length > 0)));
    }
    private static IntPtr _event;

    /// <summary>A hit in several parts is one sentence: it is told once the life total has held still.</summary>
    private static void Compare(BattleUnit u)
    {
        if (!All.TryGetValue(u.Pointer, out var k)) { All[u.Pointer] = new Known { Hp = u.GetCurrentHp(), Shown = u.GetCurrentHp(), Dead = u.IsDead, State = Units.Conditions(u) }; return; }
        var t = ModEntry.Text; var hp = u.GetCurrentHp(); if (hp != k.Hp) { k.Hp = hp; k.Still = 0; return; }
        if (++k.Still < 15) return;
        var name = Units.Name(u); var change = hp - k.Shown; var how = string.Concat(k.Notes.Where(n => n != "battle.miss" || change == 0).Select(n => t.Get(n) + ", "));
        if (change != 0) Tell(t.Get(change < 0 ? "battle.damage" : "battle.heal", "name", name, "how", how, "value", Math.Abs(change), "hp", hp, "max", u.GetTotalHp()));
        else if (k.Notes.Contains("battle.miss")) Tell(t.Get("battle.missed", "name", name));
        k.Shown = hp; k.Notes.Clear();
        var state = Units.Conditions(u);
        if (state != k.State) { k.State = state; if (!u.IsDead) Tell(state.Length > 0 ? t.Get("battle.state", "name", name, "state", state) : t.Get("battle.state_over", "name", name)); }
        if (u.IsDead != k.Dead) { k.Dead = u.IsDead; Tell(t.Get(k.Dead ? "battle.down" : "battle.back", "name", name)); }
    }

    private static IEnumerable<string> Lines(BattlePartyManager m)
    {
        var t = ModEntry.Text; var gems = new List<string>();
        foreach (EnergyType e in Enum.GetValues(typeof(EnergyType)))
            if (e != EnergyType.Null && m.PlayerParty.GetEnergyNum(e) is > 0 and var n) gems.Add(t.Get("gem." + e.ToString().ToLowerInvariant(), "count", n));
        yield return t.Get("battle.gems", "gems", gems.Count == 0 ? "0" : string.Join(", ", gems));
        foreach (var p in new[] { m.MonsterParty, m.PlayerParty }) { var l = p.GetUnitList(false); for (var i = 0; i < l.Count; i++) yield return Units.Line(l[i]); }
    }

    // the table marks the end of a name's parts with "$": "Corte$$", "Avispa$Punzada$"
    internal static string CardName(int id) => CardMstList.Instance()?.Get(id)?.TryCast<CardMst>() is { } c
        ? string.Join(", ", (TextManager.Instance().CategoryGet(TextManager.Category.CardName, c.CardNameTextID, null) ?? "").Split('$').Select(TextCleaner.Clean).Where(p => p.Length > 0)) : "";

    private static string Names(Il2CppSystem.Collections.Generic.List<BattleUnit> l, Func<BattleUnit, string>? name = null)
    {
        var n = new List<string>(); for (var i = 0; i < l.Count; i++) n.Add((name ?? Units.Name)(l[i]));
        return string.Join(", ", n.GroupBy(x => x).Select(g => g.Count() == 1 ? g.Key : ModEntry.Text.Get("count_of", "count", g.Count(), "name", g.Key)));
    }

    private static void Tell(string text) => ModEntry.Speech.SayEvent(text);
}
