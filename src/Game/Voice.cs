using Il2CppCardAnalogica;
using UnityEngine;
using VoiceOfCards.Game.Hooks;
namespace VoiceOfCards.Game;

/// <summary>The game master speaks much of the story, in Japanese or English. When that is also the language of the text, reading the
/// card as well would only talk over the voice. The voice starts just before its card is laid down, and only the first time.</summary>
internal static class Voice
{
    public static void Install(HarmonyLib.Harmony h) => Patcher.Try(h, typeof(GameSoundManager), nameof(GameSoundManager.VoicePlay), postfix: AfterPlay);
    private static float _at = -1; // when the last voice began, until a card or a subtitle has taken it
    private static void AfterPlay(int index, bool __result, float delay)
    {
        if (__result) _at = Time.unscaledTime + delay;
#if DEV
        Core.Log.Info($"Voice {index}: {(__result ? "plays" : "heard before")}");
#endif
    }

    /// <summary>Whether the voice speaks the line that has just appeared, so that the mod need not. Each voice counts for one line.</summary>
    public static bool Speaks()
    {
        var fresh = _at >= 0 && Time.unscaledTime - _at < 4; _at = -1;
        return fresh && ModEntry.Settings.Voiced.Value == "voice" && GameSystemInfo.Instance() is { } s && s.Language == s.VoiceLanguage && s.GetStockVolume(Il2CppUIFramework.CriSoundProcess.Type.Voice) > 0;
    }
}
