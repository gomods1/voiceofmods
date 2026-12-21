using System;
using System.Collections.Generic;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game;

/// <summary>Effects that stay on a card of the map: bubbles over the places to look for on a dark sea floor, a glow around a spirit. The game keeps a
/// list of all effects that are playing; one that is still there after a while belongs to the card and is part of its name.</summary>
internal static class CardEffects
{
    private const float Lasting = 2.5f;
    private static readonly Dictionary<IntPtr, float> Since = new(); private static readonly Dictionary<IntPtr, string> OnCard = new();
    private static float _next; private static string _lastError = "";

    /// <summary>The words for what plays on this card, or nothing.</summary>
    public static string On(MapCardInfo c) => OnCard.Count > 0 && c.GetGameObject() is { } o && o != null && OnCard.TryGetValue(o.transform.Pointer, out var key) ? ModEntry.Text.Get("effect." + key) : "";

    public static void Update()
    {
        if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.3f;
        try
        {
            OnCard.Clear(); var list = EffectManager.Instance()?.effectComponent?.effectList; var alive = new HashSet<IntPtr>();
            for (var i = 0; list != null && i < list.Count; i++)
            {
                if (list[i]?.TryCast<SpfxEffect>() is not { } e || e.gameObject == null) continue;
                alive.Add(e.Pointer); if (!Since.TryGetValue(e.Pointer, out var at)) Since[e.Pointer] = at = Time.unscaledTime;
                if (Time.unscaledTime - at >= Lasting && Motions.EffectKey(e.prefabPath) is { } key && key != "none" && e.gameObject.transform.parent is { } card && card != null) OnCard[card.Pointer] = key;
            }
            foreach (var gone in new List<IntPtr>(Since.Keys)) if (!alive.Contains(gone)) Since.Remove(gone);
        }
        catch (Exception x) { if (x.Message != _lastError) Log.Error("Card effects: " + x); _lastError = x.Message; }
    }
}
