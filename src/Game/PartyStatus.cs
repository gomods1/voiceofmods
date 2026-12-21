using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using Il2CppTMPro;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>The party as the main menu shows it: portraits without a name, each with a card of numbers under it. A review
/// buffer while the menu is open, and the details of a portrait that is being chosen.</summary>
internal static class PartyStatus
{
    private static readonly AnnouncementBuffer Party = ModEntry.Buffers.Register(new AnnouncementBuffer("buffer.party", startOnTop: false));
    private static bool _filled;
    private static string _lastError = "";

    public static string Name(MenuCard3DCharacter c) => TextCleaner.Clean(c.CharacterInfo?.GetName() ?? "");

    /// <summary>"NV 1", "PV 21/21"...: label and number are separate texts with the same object name.</summary>
    public static List<string> Lines(StatusMenuCard card)
    {
        var all = card.GetComponentsInChildren<TMP_Text>(false).Where(t => t != null && t.transform.parent != null).ToList(); var r = new List<string>();
        foreach (var label in all.Where(t => t.transform.parent.name == "StatusLabels"))
        {
            var value = all.FirstOrDefault(t => t.name == label.name && t.transform.parent.name == "StatusContent");
            if (value != null && TextCleaner.Clean(value.text) is { Length: > 0 } v) r.Add($"{TextCleaner.Clean(label.text)} {v}");
        }
        return r;
    }

    public static List<string> Lines(MenuCard3DCharacter c)
    {
        var v = StatusView.Instance; var who = v?.displayCharacterCards; var what = v?.displayStatusCards;
        for (var i = 0; who != null && what != null && i < who.Count && i < what.Count; i++)
            if (who[i].CharacterInfo?.CharacterMstID == c.CharacterInfo?.CharacterMstID && what[i] != null) return Lines(what[i]);
        return c.CharacterInfo is { } info && Numbers.TryGetValue(info.CharacterMstID, out var seen) ? seen : c.CharacterInfo is { } other ? InReserve(other) : new List<string>(); // the row of numbers is put away inside a section
    }
    /// <summary>Whoever waits in the reserve has no card of numbers anywhere: the same five, under the names the others' cards give them.</summary>
    private static List<string> InReserve(CharacterDeckInfo c)
    {
        var r = new List<string>(); var names = Numbers.Values.FirstOrDefault(n => n.Count >= 5); if (names == null || c.GetStatusInfo() is not { } s) return r;
        var values = new[] { s.BaseLv.ToString(), $"{s.BaseNowHp}/{c.GetTotalMaxHp()}", c.GetTotalAtk().ToString(), c.GetTotalDef().ToString(), c.GetTotalSpd().ToString() };
        for (var i = 0; i < 5; i++) r.Add(names[i][..(names[i].LastIndexOf(' ') + 1)] + values[i]);
        return r;
    }
    private static readonly Dictionary<int, List<string>> Numbers = new(); private static readonly Dictionary<int, string> Names = new();
    public static string? NameOf(int characterId) => Names.TryGetValue(characterId, out var n) ? n : null;

    /// <summary>Attack, defence, speed and life as the slip on a portrait shows them: a value, or "from to" where the lit piece of equipment changes it.</summary>
    public static List<string> Slip(CharacterEquipMemo? m, bool changesOnly = false)
    {
        var r = new List<string>(); if (m == null || !m.gameObject.activeInHierarchy) return r;
        string Read(TextMeshPro? x) => x != null && x.gameObject.activeInHierarchy && x.enabled ? TextCleaner.Clean(x.text) : "";
        var all = new[] { m.atkParam, m.defParam, m.spdParam, m.hpParam };
        for (var i = 0; i < 4; i++)
        {
            var p = all[i]; if (p == null) continue;
            var after = Read(p.afterParamUp) is { Length: > 0 } up ? up : Read(p.afterParamDown); var before = Read(p.beforeParam); var changes = after.Length > 0 && before.Length > 0;
            var v = changes ? ModEntry.Text.Get("stat.change", "before", before, "after", after) : changesOnly ? "" : Read(p.currentParam);
            if (v.Length > 0) r.Add(ModEntry.Text.Get(CardText.StatWords[i], "value", v));
        }
        return r;
    }

    public static void Update()
    {
        if (UnityEngine.Time.frameCount % 20 != 0) return;
        try
        {
            var who = Screens.MenuReader.IsOpen ? StatusView.Instance?.displayCharacterCards : null;
            if (who == null || who.Count == 0) { if (_filled) { Party.Clear(); _filled = false; } return; }
            var lines = new List<string>();
            for (var i = 0; i < who.Count; i++) if (who[i]?.CharacterInfo is { } info) { Names[info.CharacterMstID] = Name(who[i]); if (Lines(who[i]) is { Count: > 0 } n) Numbers[info.CharacterMstID] = n; }
            for (var i = 0; i < who.Count; i++) lines.Add(string.Join(", ", new[] { Name(who[i]) }.Concat(Lines(who[i]))));
            Party.Set(lines); _filled = true;
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Party: " + e); _lastError = e.Message; }
    }
}
