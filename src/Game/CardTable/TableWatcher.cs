using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.CardTable;

/// <summary>What happens at the card table: the messages laid down, cards dealt and thrown, sets made and lost, points. Everything is
/// compared with what was last told, so the cause does not matter. The table itself is a review buffer.</summary>
internal static class TableWatcher
{
    private sealed class Pile
    {
        private HashSet<IntPtr> _told = new(); private int _count = -1; private float _since;
        /// <summary>What is new in a pile, once it has stopped changing.</summary>
        public List<CMG_PlayingCardInfo>? Settled(List<CMG_PlayingCardInfo> now)
        {
            if (now.Count != _count) { _count = now.Count; _since = UnityEngine.Time.unscaledTime; return null; }
            if (UnityEngine.Time.unscaledTime - _since < 0.7f) return null;
            var fresh = now.Where(c => !_told.Contains(c.Pointer)).ToList(); _told = now.Select(c => c.Pointer).ToHashSet(); return fresh;
        }
    }
    private sealed class Seat { public readonly Pile Hand = new(); public List<IntPtr> Sets = new(); public int Points; public List<string> Effects = new(); }
    private static readonly AnnouncementBuffer Table = ModEntry.Buffers.Register(new AnnouncementBuffer("buffer.table", startOnTop: false));
    private static readonly Dictionary<int, Seat> Seats = new();
    private static readonly HashSet<IntPtr> Messages = new();
    private static readonly List<(string Name, string Text)> Fresh = new(); // the same effect often falls on several players at once
    private static Pile _common = new();
    private static string _lastError = "", _set = "";
    private static bool _open, _all, _slid;

    public static void Install(HarmonyLib.Harmony h)
    {
        Hooks.Patcher.Try(h, typeof(CMG_ProcessOtherInfoViewCtrl), nameof(CMG_ProcessOtherInfoViewCtrl.SlidePlayerBoard), postfix: AfterSlide);
        Hooks.Patcher.Try(h, typeof(CMG_GameView), nameof(CMG_GameView.RollDiceAnime), postfix: AfterRoll);
    }
    private static void AfterSlide() => _slid = true;
    /// <summary>The number is known when the dice is thrown; it is told when it lies still.</summary>
    private static void AfterRoll(int __2)
    {
        _dice = __2; _rolled = UnityEngine.Time.unscaledTime; _missing = null; var running = TableReader.Manager?.processManager?.executeProcessList;
        for (var i = 0; running != null && i < running.Count; i++)
        {
            if (running[i].TryCast<CMG_ProcessRollDiceDestCardSet>() != null) _rolled = -1; // here the game writes the number on a card
            if (running[i].TryCast<CMG_ProcessRollDiceTurnEnd>() is { } p) _missing = p;
        }
    }
    private static int _dice; private static float _rolled = -1; private static CMG_ProcessRollDiceTurnEnd? _missing;
    private static void Dice()
    {
        if (_rolled < 0 || UnityEngine.Time.unscaledTime - _rolled < 0.5f || DiceManager.Instance() is { } d && d.IsDiceAnim()) return;
        // the lost turn is only drawn as a mark on the player; a set that cancels it is shown by the game
        var lost = _missing is { isTurnEndActin: true, invalidSkipSetInfo: null }; _rolled = -1; _missing = null;
        Tell(ModEntry.Text.Get(lost ? "table.dice_lost" : "table.dice", "value", _dice));
    }

    public static string CommonArea => TextCleaner.Clean(TextManager.Instance()?.Get("MultiSharedCardPlateName") ?? "");

    public static void Update()
    {
        try
        {
            TableReader.Online = GameScenes.ActiveName == nameof(MultiplayScene) && !Il2CppAlim.AlimNetwork.OfflineMode; TableReader.AtTable = GameScenes.ActiveName == nameof(MultiplayScene) && !TableReader.Online; // against other people the mod stays out
            var v = TableReader.View; if (v == null) { if (_open) Forget(); return; }
            _open = true; Told(v); Dice(); if (UnityEngine.Time.frameCount % 6 != 0) return;
            var g = CMG_GameInfo.Instance(); var players = g?.PlayerInfoList; if (g == null || players == null || players.Count == 0) return;
            var t = ModEntry.Text;
            for (var i = 0; i < players.Count; i++) Compare(players[i]);
            foreach (var e in Fresh.GroupBy(x => x.Text)) Tell(t.Get("table.effect_new", "name", string.Join(", ", e.Select(x => x.Name)), "text", e.Key));
            Fresh.Clear();
            if (_common.Settled(TableWords.List(g.SharePlayingCardList)) is { Count: > 0 } fresh) Tell(t.Get("table.common_new", "area", CommonArea, "cards", string.Join(", ", fresh.Select(TableWords.Card))));
            Table.Set(Lines(g)); Looking(v);
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Card table: " + e); _lastError = e.Message; }
    }

    private static void Forget() { _open = false; Seats.Clear(); Messages.Clear(); _common = new(); Table.Clear(); _all = _slid = false; _rolled = -1; _missing = null; }

    /// <summary>Messages are laid on stacks at fixed places; only the top card of each can be read.</summary>
    private static void Told(CMG_GameView v)
    {
        var o = v.OperationBoard; var l = v.LargeInfoObj; var now = new List<IntPtr>();
        foreach (var place in new[] { l?.MessageLeftObj, l?.MessageCenterObj, l?.MessageRightObj, l?.MessageMenuObj, o?.MessageLeftObj, o?.MessageCenterObj, o?.MessageRightObj })
        {
            var stack = place == null ? null : place.StackObj?.cardObjList; if (stack == null) continue;
            for (var i = 0; i < stack.Count; i++) if (stack[i] is { } c && c != null) { now.Add(c.Pointer); if (Messages.Add(c.Pointer) && i == stack.Count - 1) Message(c); }
        }
        Messages.RemoveWhere(m => !now.Contains(m));
    }

    private static void Message(CMG_CardObjectBase c)
    {
        // a player's portrait beside a message says nothing the message does not
        if (c.targetInfo?.TryCast<CMG_PlayerCardInfo>() != null || TableWords.Aloud(c) is not { Length: > 0 } text) return;
        if (c.targetInfo?.TryCast<CMG_CardSetInfo>() != null) { if (text == _set) return; _set = text; } // it is moved to another place when its effect starts
        Tell(text);
    }

    /// <summary>Cards come one after the other: they are told together once no more arrive.</summary>
    private static void Compare(CMG_GamePlayerInfo p)
    {
        var t = ModEntry.Text; var hand = TableWords.List(p.PlayingCardList); var sets = new List<CMG_CardSetInfo>(); var l = p.CardSetList;
        for (var i = 0; l != null && i < l.Count; i++) sets.Add(l[i]);
        var effects = TableWords.Effects(p); var points = p.GetCardSetScore(); var name = TableWords.Name(p);
        if (!Seats.TryGetValue(p.IdxID, out var s)) s = Seats[p.IdxID] = new Seat();
        if (s.Hand.Settled(hand) is { Count: > 0 } drawn) Tell(t.Get(p.IsPlayer ? "table.drawn" : "table.drawn_other", "name", name, "cards", string.Join(", ", drawn.Select(TableWords.Card))));
        var fresh = sets.Where(x => !s.Sets.Contains(x.Pointer)).ToList(); var lost = s.Sets.Count(x => sets.All(y => y.Pointer != x));
        foreach (var x in fresh) Tell(t.Get("table.set_new", "name", name, "set", TableWords.Set(x)));
        if (lost > 0) Tell(t.Get("table.set_lost", "name", name));
        if (points != s.Points && (fresh.Count != 1 || fresh[0].GetScore() != points)) Tell(t.Get("table.points", "name", name, "points", points));
        foreach (var e in effects.Except(s.Effects)) Fresh.Add((name, e));
        s.Sets = sets.Select(x => x.Pointer).ToList(); s.Points = points; s.Effects = effects;
    }

    private static IEnumerable<string> Lines(CMG_GameInfo g)
    {
        var t = ModEntry.Text; var p = g.PlayerInfoList;
        yield return CommonArea + ": " + (g.SharePlayingCardList.Count == 0 ? t.Get("table.none") : TableWords.Cards(g.SharePlayingCardList));
        for (var i = 0; i < p.Count; i++) { var r = TableWords.Player(p[i]); yield return CardText.Sentences(new[] { r.Summary }.Concat(r.Details)); }
        yield return t.Get("table.deck", "count", g.PlayingCardDeck.Count);
    }

    /// <summary>The game's own views of the table: E for everyone, N and M for one player after the other.</summary>
    private static void Looking(CMG_GameView v)
    {
        var all = TableReader.Manager?.processManager?.GetGameState().ToString() == "AllInfoView"; var g = CMG_GameInfo.Instance();
        if (all && !_all) foreach (var line in Lines(g)) ModEntry.Speech.Say(line);
        if (_all && !all) TableReader.Returned++;
        _all = all; if (!_slid) return; _slid = false; var i = v.PlayerBoardCtrl.NowPlayerIdx;
        if (i >= 0 && i < g.PlayerInfoList.Count) { var r = TableWords.Player(g.PlayerInfoList[i]); ModEntry.Speech.Say(CardText.Sentences(new[] { r.Summary }.Concat(r.Details))); }
    }

    private static void Tell(string text) => ModEntry.Speech.SayEvent(text);
}
