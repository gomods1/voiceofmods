using System.Linq;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game.Screens;

/// <summary>Picks the reader of the screen in front, from game state, and speaks its selection when it changes.</summary>
internal sealed class ScreenRouter
{
    private readonly IScreenReader[] _readers; // most specific first: overlays before the scene under them
    private IScreenReader? _current;
    private string? _key;
    private string _scene = "", _lastError = "";
    public ScreenRouter(params IScreenReader[] readers) => _readers = readers;
    public string Current => _current?.Id ?? "none";

    /// <summary>No key stays silent: at the end of a list, or where there is only one thing, an arrow changes nothing, so the
    /// selected thing is said again. On the map every step has an answer of its own, but where no card lies there is nothing to step on.</summary>
    private void AnswerArrow(IScreenReader r)
    {
        var at = Hooks.InputHooks.ArrowAt; if (at < 0 || at == _answered || UnityEngine.Time.unscaledTime - at < 0.4f) return;
        _answered = at; if (r is FieldReader && UnityEngine.Time.unscaledTime - at > 1) return; // pressed during an event, which is over now
        if (Hooks.InputHooks.SaidAtArrow == ModEntry.Speech.Count) ModEntry.Speech.Say(r is FieldReader ? ModEntry.Text.Get("map.edge") : _heard);
    }
    /// <summary>The game only buzzes when an item cannot be used on somebody: the line that says "unavailable" comes again.</summary>
    private void AnswerConfirm(IScreenReader r)
    {
        var at = Hooks.InputHooks.ConfirmAt; if (at < 0 || at == _confirmed || UnityEngine.Time.unscaledTime - at < 0.8f) return;
        _confirmed = at; if ((r is ItemReader || (r is MenuReader && MenuReader.Inert)) && Hooks.InputHooks.SaidAtConfirm == ModEntry.Speech.Count) ModEntry.Speech.Say(_heard);
    }
    private float _answered = -1, _confirmed = -1; private string _heard = "";

    public void Update()
    {
        try
        {
            var scene = GameScenes.ActiveName;
            if (scene != _scene) { _scene = scene; Log.Info("Scene: " + (scene.Length == 0 ? "none" : scene)); }
            var r = _readers.FirstOrDefault(x => x.IsActive(scene));
            if (r != _current) { _current = r; _key = null; ModEntry.Buffers.ClearFocus(); Log.Info("Screen: " + Current); }
            var key = r?.FocusKey();
            if (r == null || key == null) return;
            if (key == _key) { AnswerArrow(r); AnswerConfirm(r); return; }
            var readout = r.ReadFocus();
            if (readout == null || readout.Summary.Length == 0) return; // text not filled in yet: try again next frame
            _key = key;
            ModEntry.Buffers.SetFocus(readout);
            _heard = readout.Summary; if (r is FieldReader && FieldReader.JustTold) return; var hint = Help.Hint(r.Id); ModEntry.Speech.Say(hint.Length == 0 ? _heard : CardText.Sentences(new[] { _heard, hint }));
        }
        catch (System.Exception e) { if (e.Message != _lastError) Log.Error($"Screen {Current}: {e}"); _lastError = e.Message; }
    }
}
