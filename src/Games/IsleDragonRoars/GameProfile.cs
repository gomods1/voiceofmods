using MelonLoader;
using VoiceOfCards.Game;

[assembly: MelonInfo(typeof(ModEntry), "Voice of Cards Accessibility", ModEntry.Version, "voiceofmods")]
[assembly: MelonGame("SQUARE ENIX CO., LTD.", "Voice of Cards The Isle Dragon Roars")]

namespace VoiceOfCards.Game;

/// <summary>Everything that is true only of Voice of Cards The Isle Dragon Roars.</summary>
internal static class GameProfile
{
    public const string Id = "isle";
    public const string Title = "Voice of Cards The Isle Dragon Roars";
    /// <summary>Game versions this build was made for; any other version is announced and left unhooked.</summary>
    public static readonly string[] TestedVersions = { "1.0.3" };
}
