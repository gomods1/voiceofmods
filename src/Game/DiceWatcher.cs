using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Game.Hooks;
namespace VoiceOfCards.Game;

/// <summary>Dice roll over the table for a skill, for an attempt to flee and in the story. The number is known when they are thrown and told when
/// they lie still. At the card game's table its own watcher does this.</summary>
internal static class DiceWatcher
{
    private static readonly List<int> Rolled = new(); private static float _at; private static bool _spinning; private static string _lastError = "";
    public static void Install(HarmonyLib.Harmony h) => Patcher.Try(h, typeof(DiceManager), nameof(DiceManager.DiceDrop), postfix: AfterDrop);
    private static void AfterDrop(int __2) => Patcher.Guard("dice", () => { if (GameScenes.Active?.TryCast<MultiplayScene>() == null) { Rolled.Add(__2); _at = Time.unscaledTime; } });

    public static void Update()
    {
        if (Rolled.Count == 0 || Time.unscaledTime - _at < 0.5f) return;
        try
        {
            var t = ModEntry.Text; var d = DiceManager.Instance();
            if (d != null && d.IsRotationAnim()) { if (!_spinning) ModEntry.Speech.SayEvent(t.Get("dice.rolling")); _spinning = true; _at = Time.unscaledTime; return; } // they spin until a key lets them fall
            if (Time.unscaledTime - _at < 6 && d != null && d.IsDiceAnim()) return;
            _spinning = false; var text = Rolled.Count == 1 ? t.Get("table.dice", "value", Rolled[0]) : t.Get("dice.many", "values", string.Join(", ", Rolled), "sum", Rolled.Sum());
            Rolled.Clear(); ModEntry.Speech.SayEvent(text);
        }
        catch (Exception e) { Rolled.Clear(); if (e.Message != _lastError) Log.Error("Dice: " + e); _lastError = e.Message; }
    }
}
