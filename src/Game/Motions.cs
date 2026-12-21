using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game;

/// <summary>What happens to the cards of a scene: they shake, lunge, fall over, burn or shine. The events do this with commands of their own;
/// cards sliding in and out are left out, because the cards themselves are read. StoryWatcher tells the lines after the cards they belong to.</summary>
internal static class Motions
{
    private static readonly List<(string What, string? Who, float At)> Waiting = new();
    private static readonly Dictionary<string, float> Told = new();
    private static readonly List<(string Start, string Key)> Effects = new(); // effects.txt: beginning of the effect's file name = words

    public static void Install(HarmonyLib.Harmony h)
    {
        using (var s = typeof(Motions).Assembly.GetManifestResourceStream("VoiceOfCards.effects.txt"))
            if (s == null) Log.Error("effects.txt is missing from the build");
            else foreach (var line in new StreamReader(s).ReadToEnd().Split('\n'))
                if (line.Trim().Split(" = ") is { Length: 2 } kv && !line.StartsWith('#')) Effects.Add((kv[0], kv[1]));
        Hooks.Patcher.Try(h, typeof(EventCmd3DImageAnim), nameof(EventCmd3DImageAnim.DoCommand), prefix: BeforeMove);
        Hooks.Patcher.Try(h, typeof(EventCmdEffectPlay), nameof(EventCmdEffectPlay.DoCommand), prefix: BeforeEffect);
        Hooks.Patcher.Try(h, typeof(EventCmdCameraShake), nameof(EventCmdCameraShake.DoCommand), prefix: BeforeShake);
    }

    // The commands run every frame until they are done; only the first call counts.
    private static void BeforeMove(EventCmd3DImageAnim __instance)
    {
        if (__instance.Status != EventCmd3DImageAnim.CommandStatus.Start) return;
        Hooks.Patcher.Guard("motion", () =>
        {
            var c = __instance; float x = Math.Abs(c.PositionX), y = Math.Abs(c.PositionY), z = Math.Abs(c.AngleZ);
            var what = c.AnimName switch
            {
                "ShakePosition" => y > x ? "bounce" : "shake",
                "PunchPosition" => y > x ? "hop" : "lunge",
                "RotateTo" or "RotateBy" => z is >= 60 and <= 120 ? "fall" : z > 300 ? "spin" : null,
                "Spin_Z" or "Spin_Y" => "spin",
                _ => null
            };
            if (what != null && Who(c.id) is { } who) Waiting.Add(("motion." + what, who, Time.unscaledTime));
        });
    }

    private static void BeforeShake(EventCmdCameraShake __instance)
    {
        if (__instance.State == EventCmdCameraShake.CameraState.Init) Hooks.Patcher.Guard("shake", () => Waiting.Add(("motion.table", null, Time.unscaledTime)));
    }

    private static void BeforeEffect(EventCmdEffectPlay __instance)
    {
        if (__instance.CmdState != EventCmdEffectPlay.State.Init) return;
        Hooks.Patcher.Guard("effect", () =>
        {
            var file = EffectMstList.Instance()?.Get(__instance.EffectID)?.TryCast<EffectMst>()?.FileName ?? "";
            var key = EffectKey(file); if (key == null) { Log.Warn($"No words for the effect {__instance.EffectID} {file}"); return; }
            if (key == "none") return;
            Waiting.Add(("effect." + key, __instance.CardType == 1 ? Who(__instance.CardID) : Place(__instance.CardID), Time.unscaledTime));
        });
    }

    internal static string? EffectKey(string? file) => file == null ? null : Effects.FirstOrDefault(e => file.Contains(e.Start)).Key;

    private static string? Place(int card) => GameScenes.Active?.TryCast<FieldScene3D>()?.mapInfo?.GetCardInfoByMapCardID(card) is { } c && !c.IsBack() ? FieldReader.Name(c) : null;

    /// <summary>The card of a scene by the number its events use: a name if the player knows it, else the first words of the description.</summary>
    private static string? Who(int id)
    {
        var layers = GameInstance.Singleton?.engine?.GraphicManager?.layers; if (layers == null) return null;
        for (var i = 0; i < layers.Count; i++) if (layers[i] is { } l && l != null && l.name == "EventCmdImageKey" + id) return Who(Pictures.Of(l));
        return null;
    }
    public static string? Who(CardMst? card) => Pictures.Known(card) ?? Pictures.Describe(card)?.Split(',', '、')[0]
        ?? (card != null && BattleWatcher.CardName(card.CardMstID) is { Length: > 0 } name ? name : null);

    /// <summary>The lines to tell now. Cards that do the same thing at the same time share one line, and a movement repeated in a row is told once.</summary>
    public static IEnumerable<string> Take()
    {
        if (Waiting.Count == 0 || Time.unscaledTime - Waiting[0].At < 0.15f) return Array.Empty<string>();
        var lines = Waiting.GroupBy(w => w.What).Select(g => (g.Key, Who: g.Select(w => w.Who).OfType<string>().Distinct().ToList())).Select(g =>
        {
            var name = string.Join(", ", g.Who);
            if (g.Key.StartsWith("effect.")) return name.Length == 0 ? ModEntry.Text.Get(g.Key) : ModEntry.Text.Get("effect.on", "effect", ModEntry.Text.Get(g.Key), "name", name);
            return ModEntry.Text.Get(g.Who.Count > 1 ? g.Key + ".many" : g.Key, "name", name);
        }).Where(l => !Told.TryGetValue(l, out var t) || Time.unscaledTime - t > 8).ToList();
        Waiting.Clear(); foreach (var l in lines) Told[l] = Time.unscaledTime;
        return lines;
    }
}
