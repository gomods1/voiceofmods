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

/// <summary>Speaks every story card when it comes into view. All of them, single or in a series, are layers of the event
/// engine's graphic manager; ScenarioTextManager only knows series of two or more. A card that leaves the view is
/// forgotten, so stepping back to it reads it again.</summary>
internal static class StoryWatcher
{
    private sealed class Seen { public string Text = ""; public int Same; public bool Spoken; public CardMst? Picture; }
    private static readonly Dictionary<IntPtr, Seen> Cards = new();
    /// <summary>Whether a picture is described aloud now; it is in the buffer in any case.</summary>
    public static bool FirstTime(CardMst picture) => ModEntry.Settings.Pictures.Value switch { "always" => true, "never" => false, _ => ModEntry.Seen.FirstTime(Terrain.Plain(picture)) };
    private static readonly System.Text.StringBuilder Past = new(); // what the story has told
    /// <summary>True when the story has said this name: a portrait may then be called by it without giving anything away.</summary>
    public static bool Heard(string name) => Past.ToString().Contains(name);
    private static readonly List<CardMst> Left = new(); // portraits that went away while others stayed
    private static string _title = "", _lastError = "";

    /// <summary>The game master's spoken lines, shown as subtitles.</summary>
    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(TelopViewManager), nameof(TelopViewManager.TextViewDraw), postfix: AfterSubtitle);
    private static void AfterSubtitle(string __0) => Hooks.Patcher.Guard("subtitle", () => { _subtitle = TextCleaner.Clean(__0); _subtitleFrame = Time.frameCount; });
    private static string _subtitle = ""; private static int _subtitleFrame; // told a moment later: by then its voice has started

    public static void Update()
    {
        try
        {
            if (_subtitle.Length > 0 && Time.frameCount - _subtitleFrame > 2) { Tell(_subtitle, Voice.Speaks()); _subtitle = ""; }
            var layers = GameInstance.Singleton?.engine?.GraphicManager?.layers;
            if (layers == null || layers.Count == 0) { if (Cards.Count > 0) Cards.Clear(); Left.Clear(); _title = ""; TellMotions(); return; }
            var visible = new HashSet<IntPtr>(); var ready = new List<(int Order, Seen Card, List<string> Lines, CardMst? Picture)>();
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (layer == null || ChoiceReader.IsOption(layer.name) || !IsOnScreen(layer)) continue;
                visible.Add(layer.Pointer);
                var hidden = Pictures.FaceDown(layer); // its text is there already, but nobody at the table can read it
                var lines = hidden ? new List<string> { ModEntry.Text.Get("field.unknown") } : CardText.Read(layer.gameObject); var picture = Pictures.Of(layer); if (picture != null && !Terrain.IsPicture(picture)) picture = null;
                if (lines.Count == 0 && picture == null) continue;
                var text = string.Join("\n", lines) + "\n" + picture?.CardMstID;
                if (!Cards.TryGetValue(layer.Pointer, out var c)) Cards[layer.Pointer] = c = new Seen();
                c.Picture = picture;
                // a prefab's sample text shows for a moment before the real one: wait until it holds still
                if (c.Text != text) { c.Text = text; c.Same = 0; c.Spoken = false; continue; }
                if (c.Spoken || ++c.Same < 4) continue;
                ready.Add((layer.transform.GetSiblingIndex(), c, lines, picture));
            }
            if (ready.Count > 0) TellLeft();
            // cards laid down together are read in the order they were created; the layer list is not in that order
            foreach (var (_, card, lines, picture) in ready.OrderBy(r => r.Order))
            {
                card.Spoken = true;
                if (lines.Count == 0) { Show(picture!); continue; }
                // in a fight the damage number is a card too; the battle watcher tells it with its meaning
                if (BattleReader.Scene != null && !lines.Any(l => l.Any(char.IsLetter))) continue;
                Tell(string.Join("\n", lines.Count > 1 && lines[0] == _title ? lines.Skip(1) : lines), Voice.Speaks());
                if (lines.Count > 1) _title = lines[0];
                if (picture != null) Show(picture);
            }
            foreach (var gone in Cards.Keys.Where(k => !visible.Contains(k)).ToList())
            {
                if (Cards[gone] is { Spoken: true, Picture: { } p } && Terrain.IsPerson(p)) Left.Add(p);
                Cards.Remove(gone);
            }
            if (Cards.Values.All(c => c.Spoken)) TellMotions(); // first the cards, then what happens to them
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Story: " + e); _lastError = e.Message; }
    }

    /// <summary>A picture is described the first time it is seen. The same few portraits stand beside most texts, so later they only go
    /// to the review buffer.</summary>
    private static void Show(CardMst picture)
    {
        var words = Pictures.Describe(picture)!; var name = Pictures.Known(picture);
        var text = ModEntry.Text.Get(name == null ? "story.picture" : "story.picture_of", "name", name ?? "", "text", words);
        if (FirstTime(picture)) Tell(text); else ModEntry.Buffers.Story.Add(text);
    }

    /// <summary>At the end of a scene all cards go, a few at a time. Somebody has left only when the scene goes on with another who was there.</summary>
    private static void TellLeft()
    {
        var here = Cards.Values.Where(c => c.Picture != null).ToList();
        if (here.Any(c => c.Spoken && Terrain.IsPerson(c.Picture)))
            foreach (var p in Left.Where(p => here.All(c => Terrain.Plain(c.Picture) != Terrain.Plain(p))))
                if (Motions.Who(p) is { } name) TellMove(ModEntry.Text.Get("motion.leave", "name", name));
        Left.Clear();
    }

    private static void TellMotions() { foreach (var line in Motions.Take()) TellMove(line); }
    /// <summary>What a sighted player sees happen; aloud only if the player wants movements described.</summary>
    public static void Describe(string line) => TellMove(line);
    private static void TellMove(string line) { if (ModEntry.Settings.Motions.On) Tell(line); else ModEntry.Buffers.Story.Add(line); }

    // Answer cards wait below the picture until their choice opens; cards of earlier pages are moved out of it.
    // Unity's own flag: true while some camera really draws the text.
    private static bool IsOnScreen(CmdGraphicLayer layer)
    {
        foreach (var r in layer.GetComponentsInChildren<Renderer>(false)) if (r != null && r.enabled && r.isVisible) return true;
        return false;
    }

    private static void Tell(string text, bool voiced = false)
    {
        if (text.Length == 0) return;
        ModEntry.Buffers.Story.Add(TextCleaner.Clean(text)); if (Past.Length > 40000) Past.Remove(0, 20000); Past.Append(text).Append('\n');
        if (voiced) ModEntry.Speech.LeaveToVoice(text); else ModEntry.Speech.SayEvent(text);
    }
}
