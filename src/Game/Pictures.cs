using System;
using System.Collections.Generic;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>Words for the picture on a story card: who it is, when the game has a name for them, and what they look like.</summary>
internal static class Pictures
{
    private static Dictionary<string, string>? _heroes;

    /// <summary>Goes by where the card points. The game's own flag only knows cards of the map: a story card that was never turned counts as back.</summary>
    public static bool FaceDown(CmdGraphicLayer? layer) =>
        layer?.DefaultObject?.TargetObject?.CurrentObject is { } o && o != null && layer.Camera is { } c && c != null && Vector3.Dot(o.transform.forward, c.transform.forward) < 0;

    /// <summary>The card whose front is being shown; null for a card lying face down.</summary>
    public static CardMst? Of(CmdGraphicLayer? layer)
    {
        if (layer == null || FaceDown(layer)) return null;
        return Number(layer) is > 0 and var id ? CardMstList.Instance()?.Get(id)?.TryCast<CardMst>() : null;
    }

    // a card does not know its own number; the command that laid it does, and it keeps the layer it was laid on
    private static readonly List<EventCmd3DImage> Laid = new();
    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(EventCmd3DImage), nameof(EventCmd3DImage.DoCommand), postfix: AfterLay);
    private static void AfterLay(EventCmd3DImage __instance)
    {
        if (Laid.Count > 0 && Laid[^1].Pointer == __instance.Pointer) return; // it runs every frame until the card lies there
        Laid.RemoveAll(c => c.Pointer == __instance.Pointer); Laid.Add(__instance); if (Laid.Count > 80) Laid.RemoveAt(0);
    }
    private static int Number(CmdGraphicLayer layer) => Laid.FindLast(c => c.graphicLayer is { } l && l != null && l.Pointer == layer.Pointer)?.CardId ?? 0;

    public static string? Describe(CardMst? card) => Terrain.IsPicture(card) ? Terrain.Name(card) : null;

    /// <summary>Somebody who travels with the player: the name is known by then, also one the player typed in.</summary>
    public static string? Companion(CardMst? card)
    {
        var picture = Terrain.Plain(card); var all = PartyDeckInfoList.Instance()?.GetActiveDeckInfo()?.characterList; if (all == null || !Terrain.IsPerson(card)) return null;
        for (var i = 0; i < all.Count; i++) if (all[i] is { } c && Terrain.Plain(c.GetCardMst()) == picture) return TextCleaner.Clean(c.GetName() ?? "") is { Length: > 0 } n ? n : null;
        return null;
    }

    /// <summary>The name, if the player can know it: a companion, or somebody the story has named.</summary>
    public static string? Known(CardMst? card) => Companion(card) ?? (Who(card) is { } name && StoryWatcher.Heard(name) ? name : null);

    /// <summary>For an answer that is only a portrait: the player has to know whom they choose, travelling along or not.</summary>
    public static string? Who(CardMst? card)
    {
        if (!Terrain.IsPerson(card)) return null; if (Companion(card) is { } known) return known;
        if (_heroes == null)
        {
            _heroes = new(); var e = CardMstList.Instance().dict.GetEnumerator();
            while (e.MoveNext()) if (e.Current.Value.TryCast<CardMst>() is { CardType: 1 } c && Terrain.IsPerson(c) && BattleWatcher.CardName(c.CardMstID) is { Length: > 0 } n) _heroes.TryAdd(Terrain.Plain(c), n);
        }
        return _heroes.TryGetValue(Terrain.Plain(card), out var name) ? name : null;
    }
}
