#if DEV
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
namespace VoiceOfCards.Game.Dev;

/// <summary>Debug builds only: ways to reach later parts of a story. Everything is off unless the harness asks for it.</summary>
internal static class Cheat
{
    /// <summary>Short fights that cannot be lost.</summary>
    public static bool On;
    private static HarmonyLib.Harmony? _harmony; private static bool _patched;
    public static HarmonyLib.Harmony? Patches => _harmony;
    private static EventCmdMapMove? _move; private static int _tries;
    private static readonly Dictionary<IntPtr, bool> Pages = new();

    public static void Install(HarmonyLib.Harmony h) { _harmony = h; Hooks.Patcher.Try(h, typeof(BattleUnit), nameof(BattleUnit.DecCurrentHp), prefix: BeforeDamage); }
    private static void BeforeDamage(BattleUnit __instance, ref int __5) { if (On) __5 = __instance.IsPlayer() ? 0 : 999; }

    /// <summary>"map card [fresh]": the game's own change of map, as its events do it. "fresh" forgets what has happened on every map: all cards lie as at first.</summary>
    public static string Go(string arg)
    {
        var a = arg.Split(' '); if (GameScenes.Active?.TryCast<FieldScene3D>() == null) return "not on a map";
        if (a.Contains("fresh")) PlayerMapManager.PlayerMapClear();
        PlayerLog.Instance().isAllowJumpMoving = PlayerLog.Instance().isAllowSave = true; // the story does this when one leaves a map without long walks; the next map takes them away again
        Pages.Clear(); _move = new EventCmdMapMove { MapID = int.Parse(a[0]), CardID = int.Parse(a[1]) }; _tries = 0; return "moving";
    }
    /// <summary>"id [size]": plays an effect on a portrait of the open scene, with the command the events use.</summary>
    public static string Effect(string arg)
    {
        var layers = GameInstance.Singleton?.engine?.GraphicManager?.layers; var a = arg.Split(' '); var key = "EventCmdImageKey";
        for (var i = 0; layers != null && i < layers.Count; i++)
            if (layers[i] is { } l && l != null && l.name.StartsWith(key) && Terrain.IsPicture(Pictures.Of(l)))
            {
                EffectManager.Instance().Clear();
                _effect = new EventCmdEffectPlay { EffectID = int.Parse(a[0]), CardType = 1, CardID = int.Parse(l.name[key.Length..]), Scale = a.Length > 1 ? float.Parse(a[1]) : 1, KeyName = "look" };
                return "playing on " + l.name;
            }
        return "no portrait on the table";
    }
    private static EventCmdEffectPlay? _effect;
    /// <summary>"folder name": shows a picture the events show with PrefabCreate, in the language of the game.</summary>
    public static string Show(string arg) { var i = arg.LastIndexOf(' '); _show = new EventCmdPrefabCreate { FilePath = arg[..i], PrefabName = arg[(i + 1)..], IsExistingPerLanguage = true, IsEndWait = true }; return "showing"; }
    private static EventCmdPrefabCreate? _show;
    /// <summary>"credits" or "gameover": the command with which events show it. The story does not go on afterwards: load a save.</summary>
    public static string Ending(string arg) { _ending = arg switch { "credits" => new EventCmdShowCredit(), "gameover" => new EventCmdFieldGameOver(), _ => null }; return _ending == null ? "credits or gameover" : "running"; }
    private static EventCmd? _ending;
    /// <summary>"type": the weather or light with this number over the present map, nothing else; "" takes it away.</summary>
    public static string Weather(string arg)
    {
        if (GameScenes.Active?.TryCast<FieldScene3D>() is not { } s) return "not on a map";
        s.DebugMapEffectClear(); if (arg.Length > 0) s.DebugMapEffect(int.Parse(arg)); return "done";
    }
    public static void Update()
    {
        if (_effect != null && _effect.DoCommand()) _effect = null;
        if (_ending != null && _ending.DoCommand()) _ending = null;
        if (_show != null && _show.DoCommand()) _show = null;
        if (_move == null) return; if (++_tries > 900 || GameScenes.Active?.TryCast<FieldScene3D>() is not { } s) { _move = null; return; }
        if (s.state != FieldScene3D.State.MoveSelectLoop) return;
        // once only: a second call files the cards of this map under the number of the next one. The scene changes its map only while events run.
        var m = _move; _move = null; s.DoEventCmdMapMove(m); s.state = FieldScene3D.State.EventLoop;
    }

    /// <summary>"event page": this page of an event of the present map counts as the one whose conditions are met; it starts as usual, by stepping on its card.</summary>
    public static string Force(string arg)
    {
        var a = arg.Split(' ').Select(int.Parse).ToArray(); var map = GameScenes.Active?.TryCast<FieldScene3D>()?.mapInfo; if (map == null) return "not on a map";
        if (!_patched) _patched = Hooks.Patcher.Try(_harmony!, typeof(EventPageInfo), nameof(EventPageInfo.IsActive), postfix: AfterIsActive);
        Pages.Clear();
        for (var list = 0; list < 4; list++)
            for (var e = 0; e < map.GetEventCount(list); e++)
                if (map.GetEventInfo(list, e) is { } i && i.EventID == a[0] && i.pageList is { } p && a[1] < p.Count)
                {
                    for (var n = 0; n < p.Count; n++) Pages[p[n].Pointer] = n == a[1];
                    return $"event {a[0]} on card {i.MapCardID}, page {a[1]} of {p.Count}";
                }
        return "no such event here";
    }
    /// <summary>The whole collection counts as found, with both sides of every story, until the game is closed. Nothing is written to the save.</summary>
    public static string Album()
    {
        var c = typeof(PlayerCardCollection);
        Hooks.Patcher.Try(_harmony!, c, nameof(PlayerCardCollection.GetCollectionCardState), postfix: AfterState);
        foreach (var m in new[] { nameof(PlayerCardCollection.IsUnlocked), nameof(PlayerCardCollection.IsBackUnlocked) })
            foreach (var o in c.GetMethods().Where(x => x.Name == m)) _harmony!.Patch(o, postfix: new HarmonyLib.HarmonyMethod(typeof(Cheat).GetMethod(nameof(AfterFound), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        return "ok";
    }
    private static void AfterState(ref PlayerCardCollection.CardState __result) => __result = PlayerCardCollection.CardState.CompleteUnlock;
    private static void AfterFound(ref bool __result) => __result = true;
    /// <summary>Every kind of rules of the card game can be chosen, until the game is closed; nothing is written to the save.</summary>
    public static string AllRules() { Hooks.Patcher.Try(_harmony!, typeof(MultiSystemInfo), nameof(MultiSystemInfo.IsCardMultiFlag), postfix: AfterFlag); for (var i = 4111; i <= 4114; i++) PlayerSwitchInfo.Instance()?.Set(i, 1); return "ok"; }
    private static void AfterFlag(MultiSystemInfo.CardMultiFlagKey __0, ref bool __result) { if (__0.ToString().Contains("_PLAY_")) __result = true; }
    /// <summary>Everybody with these numbers joins the party (1010, 1020 ... are the heroes): what does the party screen say when it is full?</summary>
    public static string Join(string arg)
    {
        var deck = PartyDeckInfoList.Instance()?.GetActiveDeckInfo(); if (deck == null) return "no party";
        foreach (var id in arg.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse))
            if (!deck.IsCharacter(id)) { var c = CharacterBaseStatusInfoList.Instance().AddCharacterInfo(id); c.ParamUpdate(); c.Recovery(); deck.AddCharacter(id); }
        var l = deck.GetCharacterList(false); return $"{l.Count} in the party, {deck.GetPartyMainCharacterCount()} in front";
    }
    /// <summary>The next card with a random event has one for certain: mostly a fight. Answers with such cards around the piece, nearest first.</summary>
    public static string Encounter()
    {
        if (GameScenes.Active?.TryCast<FieldScene3D>() is not { } f || f.mapInfo is not { } map) return "not on a map";
        if (!_dice) _dice = Hooks.Patcher.Try(_harmony!, typeof(EventRandom), nameof(EventRandom.LotteryEventData), prefix: BeforeDice);
        _surely = true; var me = map.GetCardInfoByMapCardID(f.playerInfo.CurrentMapCardID); var near = new List<(float Far, int Id)>();
        for (var e = 0; e < map.GetEventCount(2); e++)
            if (map.GetEventInfo(2, e) is { } i && map.GetCardInfoByMapCardID(i.MapCardID) is { } c) near.Add((System.Math.Abs(c.MapX - me.MapX) / me.GetCardWidth() + System.Math.Abs(c.MapY - me.MapY) / me.GetCardHeight(), i.MapCardID));
        return $"{near.Count} cards: " + string.Join(" ", near.OrderBy(n => n.Far).Take(30).Select(n => $"{n.Id}({n.Far:0})"));
    }
    private static bool _dice, _surely;
    private static void BeforeDice(EventRandom __instance) { if (_surely) { _surely = false; __instance.weightNotEvent = 0; } }
    private static void AfterIsActive(EventPageInfo __instance, ref bool __result) { if (Pages.Count > 0 && Pages.TryGetValue(__instance.Pointer, out var on)) __result = on; }
}
#endif
