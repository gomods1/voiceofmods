using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game;

/// <summary>Describes the story videos while they play: what the picture shows, then the text printed in it. The lines come from
/// movies/LANGUAGE.txt and follow the player's own clock, so a pause or a skip never leaves them behind.</summary>
internal static class MovieWatcher
{
    private static readonly Dictionary<string, List<(double At, string Picture, string Printed)>> Lines = new();
    private static string _playing = "", _lastError = "";
    private static int _next;
    public static bool IsPlaying => _playing.Length > 0;

    private static string _language = "";
    /// <summary>One file per language, all with the same lines. A picture nobody has translated yet stays in English.</summary>
    private static void Load(string language)
    {
        _language = language; Lines.Clear();
        using var s = typeof(MovieWatcher).Assembly.GetManifestResourceStream($"VoiceOfCards.movies.{language}.txt") ?? typeof(MovieWatcher).Assembly.GetManifestResourceStream("VoiceOfCards.movies.en.txt");
        if (s == null) { Log.Error("The descriptions of the videos are missing from the build"); return; }
        using var r = new StreamReader(s);
        while (r.ReadLine() is { } line)
        {
            var p = line.Split('|'); if (line.StartsWith('#') || p.Length != 4) continue;
            if (!Lines.TryGetValue(p[0], out var l)) Lines[p[0]] = l = new();
            l.Add((double.Parse(p[1], CultureInfo.InvariantCulture), p[2], p[3]));
        }
    }

    public static void Update()
    {
        try
        {
            var m = MovieManager.Instance(); var view = m?.GetMovieView();
            if (view == null || !view.IsMoviePlay()) { _playing = ""; return; }
            var name = m!.GetMovieName() ?? "";
            if (name != _playing)
            {
                _playing = name; _next = 0; if (_language != ModEntry.Text.Language) Load(ModEntry.Text.Language); Log.Info($"Video: {name}, language {GameSystemInfo.Instance()?.Language}");
                if (Find(name) == null) Log.Warn($"No description for the video {name}");
            }
            var lines = Find(name); if (lines == null || _next >= lines.Count || Time(view) is not { } now || now < lines[_next].At) return;
            var (_, picture, printed) = lines[_next++];
            if (ModEntry.Settings.Movies.On) Tell(picture); else ModEntry.Buffers.Story.Add(picture);
            Tell(printed); // words of the video itself, not a description; no voice speaks them in any language
        }
        catch (Exception e) { if (e.Message != _lastError) Log.Error("Video: " + e); _lastError = e.Message; }
    }

    // the name may carry a language at its end: ca-01_mov_scenario_01-es
    private static List<(double At, string Picture, string Printed)>? Find(string name)
    { foreach (var (key, l) in Lines) if (name.Contains(key, StringComparison.OrdinalIgnoreCase)) return l; return null; }

    /// <summary>Seconds played. Only Beasts offers this itself, computed from the same numbers.</summary>
    private static double? Time(MovieView view)
    { var f = view.video?.criVideo?.player?.frameInfo; return f == null || f.tunit == 0 ? null : (double)f.time / f.tunit; }

    private static void Tell(string text) { if (text.Length == 0) return; ModEntry.Buffers.Story.Add(text); ModEntry.Speech.SayEvent(text); }
}
