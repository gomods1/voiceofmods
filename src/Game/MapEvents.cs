using System;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Text;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game;

/// <summary>What the events of a map show outside the story cards: the card that counts the steps left, the gold in the corner, the name of
/// a place on arrival and the card the view turns to.</summary>
internal static class MapEvents
{
    private static string _count = "", _told = ""; private static int _since; private static string _lastError = "";

    public static void Install(HarmonyLib.Harmony h)
    {
        Hooks.Patcher.Try(h, typeof(EventCmdDisplayCarryingGold), nameof(EventCmdDisplayCarryingGold.DoCommand), postfix: AfterPurse);
        Hooks.Patcher.Try(h, typeof(EventCmdChangePossessionGold), nameof(EventCmdChangePossessionGold.DoCommand), postfix: AfterGold);
        Hooks.Patcher.Try(h, typeof(EventCmdMapCameraMove), nameof(EventCmdMapCameraMove.DoCommand), prefix: BeforeView);
        Hooks.Patcher.Try(h, typeof(EventCmdPrefabCreate), nameof(EventCmdPrefabCreate.Initialize), postfix: AfterPicture);
        Hooks.Patcher.Try(h, typeof(EventCmdMapEffect), nameof(EventCmdMapEffect.DoCommand), prefix: BeforeWeather);
        Hooks.Patcher.Try(h, typeof(UIMapNameDisplayAnim), nameof(UIMapNameDisplayAnim.Initialize), postfix: AfterMapName);
    }

    /// <summary>"Remaining Moves: 4", with the title the card has; empty while no such card lies on the table.</summary>
    public static string Counter()
    {
        var m = CountDownManager.Instance(); if (m == null || !m.IsDisplay || m.IsHadeCard) return "";
        var cards = m.countDownAnim?.animProcesses; var title = cards != null && cards.Count > 0 && cards[0]?.cardTitleText is { } t && t != null ? TextCleaner.Clean(t.text) : "";
        return $"{(title.Length > 0 ? title : TextCleaner.Clean(TextManager.Instance().Get("RemainingSteps")))}: {m.CountValue}";
    }

    public static void Update()
    {
        try
        {
            if (GameScenes.Active?.TryCast<FieldScene3D>() is not { } s) { _count = _told = ""; Views.Clear(); _purseDue = -1; return; }
            CardEffects.Update(); FieldReader.TellUnderfoot(s); TellPurse(); TellViews(s);
            var now = Counter(); if (now != _count) { _count = now; _since = 0; }
            // a step first says where the piece stands; when an event takes over at once there is no such line
            if (_count != _told && ++_since > 90) Tell();
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Map events: " + e); _lastError = e.Message; }
    }

    public static void Tell() { if (_count == _told) return; _told = _count; if (_count.Length > 0) ModEntry.Speech.SayEvent(_count); }

    /// <summary>The gold lies in the corner while the story gives or takes some, and is counted up or down there.</summary>
    private static float _purseDue = -1;
    private static void AfterPurse(EventCmdDisplayCarryingGold __instance) { if (__instance.IsShow) _purseDue = Time.unscaledTime + 0.6f; else if (_purseDue > 0) _purseDue = Time.unscaledTime; }
    private static void AfterGold() => _purseDue = Time.unscaledTime + 0.4f; // called again and again while it counts
    private static void TellPurse()
    {
        if (_purseDue < 0 || Time.unscaledTime < _purseDue) return; _purseDue = -1;
        var card = UIMoneyAnim.Instance()?.moneyCardObject; if (card != null) ModEntry.Speech.SayEvent(string.Join(" ", CardText.Read(card)));
    }

    /// <summary>The view goes to a card and back again: a door that opens far away, somebody who appears. Told a moment later, when the card shows what
    /// happens to it. A card that walks away meanwhile is told by the map cursor.</summary>
    private static readonly System.Collections.Generic.List<(int Map, int Card, float X, float Y, float Due)> Views = new(); private static int _viewCard, _viewFrame;
    private static void BeforeView(EventCmdMapCameraMove __instance) => Hooks.Patcher.Guard("view", () =>
    {
        var again = Time.frameCount - _viewFrame <= 1 && __instance.CardID == _viewCard; _viewFrame = Time.frameCount; _viewCard = __instance.CardID;
        if (again || __instance.MoveType != 0 || GameScenes.Active?.TryCast<FieldScene3D>() is not { } s || s.playerInfo == null) return;
        if (__instance.CardID == s.playerInfo.CurrentMapCardID || s.mapInfo?.GetCardInfoByMapCardID(__instance.CardID) is not { } c) return;
        Views.Add((s.mapInfo.MapID, c.MapCardID, c.MapX, c.MapY, Time.unscaledTime + 1.3f));
    });
    private static void TellViews(FieldScene3D s)
    {
        while (Views.Count > 0 && (Views[0].Due < Time.unscaledTime || Views[0].Map != s.mapInfo?.MapID))
        {
            var v = Views[0]; Views.RemoveAt(0); if (v.Map != s.mapInfo?.MapID || s.mapInfo?.GetCardInfoByMapCardID(v.Card) is not { } c || c.MapX != v.X || c.MapY != v.Y || MapCursor.Showing(s, v.X, v.Y) is not { } shows) continue;
            if (s.mapInfo.GetCardInfoByMapCardID(s.playerInfo.CurrentMapCardID) is { } me) ModEntry.Speech.SayEvent(ModEntry.Text.Get("map.view", "place", MapCursor.Place(me, shows)));
        }
    }

    /// <summary>Weather and light over the whole table. Most maps set theirs each time they are entered, so the same one is not told twice in a row.</summary>
    private static string _weather = "";
    private static readonly string?[] Weathers = { "dark", "fog", "embers", "rays", "dark", "night", "sepia", "embers", "violet", "blue", "turquoise", "grey", "grey", "rain", "sun", "snow", "moon", "candle", "grey", null };
    private static void BeforeWeather(EventCmdMapEffect __instance) => Hooks.Patcher.Guard("weather", () =>
    {
        var n = __instance.EffectType; if (n < 0 || n >= Weathers.Length || Weathers[n] is not { } w) return;
        if (w == _weather) return; _weather = w; StoryWatcher.Describe(ModEntry.Text.Get("weather." + w));
    });

    /// <summary>In the dream world of Maiden pictures break up into blocks, and handwritten words in many languages flicker over the ground. Told when
    /// such cards come into view: the blocks once, the words once on each map.</summary>
    public static void TellLooks(FieldScene3D s)
    {
#if !ISLE
        if (GameProfile.Id != "maiden") return;
        var me = s.mapInfo.GetCardInfoByMapCardID(s.playerInfo.CurrentMapCardID); var list = s.mapInfo.GetCardInfoList(); if (me == null || list == null) return;
        float w = 5.5f * me.GetCardWidth(), h = 3.5f * me.GetCardHeight(); var seen = new System.Collections.Generic.SortedSet<string>();
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not { } c || Mathf.Abs(c.MapX - me.MapX) > w || Mathf.Abs(c.MapY - me.MapY) > h || !c.IsActive() || c.Invisible || c.IsBack()) continue;
            var look = CardMstList.Instance()?.Get(c.FrontImageMstID != 0 ? c.FrontImageMstID : c.CardMstID)?.TryCast<CardMst>()?.TextureTable ?? ""; var at = look.IndexOf('@'); if (at < 0) continue;
            if (look.IndexOf("card_effect_word0", at) is >= 0 and var word) seen.Add("look.words_" + look[word + "card_effect_word0".Length]); else if (look.IndexOf("card_mozaic", at) >= 0) seen.Add("look.blocks");
        }
        foreach (var look in seen) if (Looks.Add(look == "look.blocks" ? look : $"{look}:{s.mapID}")) StoryWatcher.Describe(ModEntry.Text.Get(look));
#endif
    }
#if !ISLE
    private static readonly System.Collections.Generic.HashSet<string> Looks = new();
#endif

    /// <summary>The title of the story appears as a picture of its own in each language.</summary>
    private static void AfterPicture(EventCmdPrefabCreate __instance) => Hooks.Patcher.Guard("title picture", () =>
    {
        const string titles = "ChapterTitleViewObject_"; if (__instance.PrefabName?.StartsWith(titles) != true) return;
        var text = ModEntry.Text.Get($"chapter.{GameProfile.Id}_{__instance.PrefabName[titles.Length..]}"); ModEntry.Buffers.Story.Add(text); ModEntry.Speech.SayEvent(text);
    });

    private static void AfterMapName(UIMapNameDisplayAnim __instance) => Hooks.Patcher.Guard("map name", () =>
    {
        var card = CardMstList.Instance()?.Get(__instance.CardMstID)?.TryCast<CardMst>(); if (card == null) return;
        var name = TextCleaner.Clean(TextManager.Instance().CategoryGet(TextManager.Category.CardName, card.CardNameTextID, null) ?? "");
        Log.Info($"Map name {__instance.CardMstID}: '{name}', on the card: {string.Join(" | ", CardText.Read(__instance.gameObject))}");
        if (name.Length > 0) ModEntry.Speech.SayEvent(name);
    });
}
