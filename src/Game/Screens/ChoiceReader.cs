using System.Linq;
using System.Text;
using Il2CppCardAnalogica;
using Il2CppTMPro;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.Screens;

/// <summary>The choice cards the game master lays out (story answers, yes or no, card targets).</summary>
internal sealed class ChoiceReader : IScreenReader
{
    private static EventCmdChoices? _cmd;
    private static int _frame;
    public string Id => "choice";

    /// <summary>The event engine calls DoCommand every frame while a choice is open, so the last call tells whether it still is.</summary>
    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(EventCmdChoices), nameof(EventCmdChoices.DoCommand), postfix: AfterDoCommand);
    private static void AfterDoCommand(EventCmdChoices __instance) { _cmd = __instance; _frame = Time.frameCount; }

    /// <summary>True for a card that is one of the open choice's answers, so it is not read as narration too.</summary>
    public static bool IsOption(string layer)
    {
        var list = _cmd?.choicesObjectList; if (list == null) return false;
        for (var i = 0; i < list.Count; i++) if (list[i]?.Obj != null && list[i].Obj.name == layer) return true;
        return false;
    }

    public bool IsActive(string scene)
    {
        if (_cmd != null && Time.frameCount - _frame > 2) _cmd = null;
        return _cmd != null && _cmd.status == EventCmdChoices.Status.StatusLoop && !_cmd.disableInput;
    }

    /// <summary>A choice confirmed by holding the key: the card rises while it is held and shows more and more of its answer.</summary>
    private static bool Held => _cmd!.choicesType.ToString() == "Squeeze";
    private string _glimpse = "";

    /// <summary>Letting go early is a look at the answer: what could be read by then is told as the card sinks back.</summary>
    private void Peek(GameObject card)
    {
        var seen = InView(card); if (seen.Length >= _glimpse.Length) { _glimpse = seen; return; }
        if (_glimpse.Length > 0) ModEntry.Speech.SayEvent(TextCleaner.Clean(_glimpse)); _glimpse = "";
        _sinking = true;
    }
    private bool _sinking;

    private static string InView(GameObject card)
    {
        var camera = card.GetComponentInParent<CmdGraphicLayer>()?.Camera; var b = new StringBuilder(); if (camera == null) return "";
        foreach (var t in card.GetComponentsInChildren<TMP_Text>(false).Where(t => !t.name.Contains("Title")))
        {
            var info = t.textInfo;
            for (var i = 0; info != null && i < info.lineCount; i++)
            {
                var line = info.lineInfo[i]; if (camera.WorldToViewportPoint(t.transform.TransformPoint(new Vector3(0, line.baseline, 0))).y < 0) break;
                for (var c = line.firstCharacterIndex; c <= line.lastCharacterIndex && c < info.characterCount; c++) b.Append((char)info.characterInfo[c].character);
                b.Append('\n');
            }
        }
        return b.ToString().Trim();
    }

    public string? FocusKey()
    {
        var i = _cmd!.choicesCtrl?.SelectIndex ?? -1; var list = _cmd.choicesObjectList;
        if (Held && list != null && i >= 0 && i < list.Count && list[i]?.Obj != null)
        {
            if (_sinking) { if (InView(list[i].Obj).Length == 0) _sinking = false; } else Peek(list[i].Obj);
        }
        return list == null || list.Count == 0 || i >= list.Count ? null : $"{_cmd.Pointer}:{i}";
    }

    /// <summary>Some answers are only a picture: whom to send, which piece to lay. Never silent, even for a picture without words.</summary>
    private static FocusReadout Picture(GameObject card, int i)
    {
        var t = ModEntry.Text; var shown = Pictures.Of(card.GetComponentInParent<CmdGraphicLayer>()); var words = Pictures.Describe(shown); var who = Pictures.Who(shown);
        var r = new FocusReadout(who ?? words ?? t.Get("choice.unnamed", "n", i + 1)); if (who != null && words != null) r.Add(words);
        return r.Add(t.Get("position", "n", i + 1, "total", _cmd!.choicesObjectList.Count));
    }

    public FocusReadout? ReadFocus()
    {
        var i = _cmd!.choicesCtrl.SelectIndex;
        // a choice opens with nothing selected: say that an answer is expected
        if (i < 0) return new FocusReadout(ModEntry.Text.Get(Held ? "choice.open_hold" : "choice.open", "count", _cmd.choicesObjectList.Count));
        var lines = CardText.Read(_cmd.choicesObjectList[i].Obj);
        if (lines.Count == 0) return Picture(_cmd.choicesObjectList[i].Obj, i);
        var r = new FocusReadout(lines[0]); // the rest of a card that has to be lifted is its answer, still out of view
        if (Held) r.Add(ModEntry.Text.Get("choice.hold")); else lines.GetRange(1, lines.Count - 1).ForEach(l => r.Add(l));
        return r.Add(ModEntry.Text.Get("position", "n", i + 1, "total", _cmd.choicesObjectList.Count));
    }
}
