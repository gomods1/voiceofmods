using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using Il2CppTMPro;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Text;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game;

/// <summary>The cards laid down after a fight: how it ended, experience, gold, finds, and what a level changed. Any button of
/// the game moves on. A number counts up on its card, so a card is told once it holds still.</summary>
internal static class BattleResultWatcher
{
    private sealed class Seen { public string Text = ""; public int Same; public bool Told; }
    private static readonly Dictionary<IntPtr, Seen> Cards = new();
    private static readonly Dictionary<IntPtr, string> Names = new(); // level card -> whose it is; the card itself only shows a picture
    private static string _lastError = "";

    public static void Install(HarmonyLib.Harmony h) =>
        Hooks.Patcher.Try(h, typeof(StatusMenuCard), nameof(StatusMenuCard.SetCharacterInformation), postfix: AfterCharacter);
    private static void AfterCharacter(StatusMenuCard __instance, CharacterDeckInfo __0) =>
        Hooks.Patcher.Guard("level card", () => { if (__0 != null) Names[__instance.Pointer] = TextCleaner.Clean(__0.GetName() ?? ""); });

    public static void Update()
    {
        try
        {
            if (BattleReader.Scene?.sceneState.ToString() != "Result") { if (Cards.Count > 0) Cards.Clear(); return; }
            if (Time.frameCount % 5 != 0) return;
            var now = new List<(bool Words, string Place, IntPtr Id, string Text)>();
            foreach (var c in UnityEngine.Object.FindObjectsOfType<BattleResultCard>())
            {
                if (!Drawn(c.title) && !Drawn(c.info)) continue;
                string title = TextCleaner.Clean(c.title?.text), info = TextCleaner.Clean(c.info?.text);
                now.Add((info.Any(char.IsLetter), Place(c.transform), c.Pointer, info.Length == 0 ? title : title.Length == 0 ? info : info.Any(char.IsLetter) ? $"{title}. {info}" : $"{title}: {info}"));
            }
            foreach (var c in UnityEngine.Object.FindObjectsOfType<LevelUpResultCard>())
                if (Drawn(c.afterLv) && Level(c) is { Length: > 0 } text) now.Add((false, "~", c.Pointer, text));
            foreach (var gone in Cards.Keys.Where(k => now.All(n => n.Id != k)).ToList()) Cards.Remove(gone);
            foreach (var (_, _, id, text) in now)
            {
                if (!Cards.TryGetValue(id, out var c)) Cards[id] = c = new Seen();
                if (c.Text != text) { c.Text = text; c.Same = 0; c.Told = false; } else c.Same++;
            }
            // the cards of one page arrive together: the sentence first, then the numbers, as one group
            if (Cards.Values.Any(c => !c.Told && c.Same < 4)) return;
            foreach (var (_, _, id, text) in now.OrderByDescending(n => n.Words).ThenBy(n => n.Place, StringComparer.Ordinal))
                if (!Cards[id].Told) { Cards[id].Told = true; if (text.Length > 0) ModEntry.Speech.SayEvent(text); }
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Battle result: " + e); _lastError = e.Message; }
    }

    private static string Level(LevelUpResultCard c)
    {
        var t = ModEntry.Text; var parts = new List<string>();
        foreach (var (key, before, after) in new[] { ("Level", c.beforeLv, c.afterLv), ("HP", c.beforeHp, c.afterHp), ("Attack", c.beforeAtk, c.afterAtk), ("Defense", c.beforeDef, c.afterDef), ("Speed", c.beforeSpd, c.afterSpd) })
        {
            string was = TextCleaner.Clean(before?.text), now = TextCleaner.Clean(after?.text); if (now.Length == 0) continue;
            // the game's own label for the line, beside the numbers on the card
            var label = c.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x => x.name == key && x.transform.parent?.name == "StatusLabels");
            parts.Add(was.Length == 0 || was == now ? $"{TextCleaner.Clean(label?.text)} {now}" : t.Get("level.change", "label", TextCleaner.Clean(label?.text), "before", was, "after", now));
        }
        return t.Get("level.up", "name", Names.TryGetValue(c.Pointer, out var n) ? n : "", "changes", string.Join(", ", parts));
    }

    private static bool Drawn(TMP_Text? t) => t != null && t.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text) && t.GetComponent<Renderer>() is { } r && r != null && r.enabled && r.isVisible;
    private static string Place(Transform x) { var s = ""; for (; x != null; x = x.parent) s = x.GetSiblingIndex().ToString("D3") + "/" + s; return s; }
}
