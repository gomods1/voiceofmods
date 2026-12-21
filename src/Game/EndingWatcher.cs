using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

/// <summary>The two scenes without any menu: "Game Over", written with one card per letter and waiting for a key, and the credits, cards with
/// names that roll by.</summary>
internal static class EndingWatcher
{
    private static readonly AnnouncementBuffer Names = ModEntry.Buffers.Register(new AnnouncementBuffer("buffer.credits", 600));
    private static string _scene = "", _lastError = ""; private static bool _said; private static int _next; private static float _busy;

    public static void Update()
    {
        try
        {
            var name = GameScenes.ActiveName;
            if (name != _scene) { _scene = name; _said = false; _next = 0; _busy = 0; }
            if (name == nameof(GameOverScene)) GameOver(); else if (name == nameof(CreditScene)) Credits();
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Ending: " + e); _lastError = e.Message; }
    }

    private static void GameOver()
    {
        // the scene takes a key only once all letters lie on the table
        if (_said || GameScenes.Active?.TryCast<GameOverScene>()?.state is not (GameOverScene.State.MainWait or GameOverScene.State.OpeWait)) return;
        _said = true; ModEntry.Speech.SayEvent(ModEntry.Text.Get("ending.game_over"));
    }

    /// <summary>More names come than a voice can read. What there is time for is read, all of it goes to a review buffer of its own.</summary>
    private static void Credits()
    {
        var view = GameScenes.Active?.TryCast<CreditScene>()?.view; if (view == null) return;
        if (!_said) { _said = true; Names.Clear(); Say(ModEntry.Text.Get("ending.credits")); }
#if ISLE
        // all cards are made at the start, are switched on when they come into view and destroyed when they have left it
        var cards = view.showCardList;
        for (; cards != null && _next < cards.Count && (cards[_next] == null || cards[_next].activeSelf); _next++)
            if (cards[_next] is { } card && card != null) Add(CardText.Read(card));
#else
        var cards = view.paramList;
        for (; cards != null && _next < cards.Count && cards[_next] is { } c && c.CardObject != null; _next++) Add(new[] { TextCleaner.Clean(c.Title ?? ""), TextCleaner.Clean(c.Message ?? "") });
#endif
    }
    private static void Add(IEnumerable<string> lines)
    {
        var line = string.Join(": ", lines.Where(l => l.Length > 0)); if (line.Length == 0) return;
        Names.Add(line); if (_busy < Time.unscaledTime + 4) Say(line);
    }
    private static void Say(string line) { _busy = Math.Max(_busy, Time.unscaledTime) + 0.4f + line.Length * 0.06f; ModEntry.Speech.SayEvent(line); }
}
