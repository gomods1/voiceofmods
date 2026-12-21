using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>Reads one screen of the game. Polled every frame, so it also notices selections the game changes itself.</summary>
internal interface IScreenReader
{
    string Id { get; }
    bool IsActive(string scene);
    /// <summary>Identity of the selected thing; speech happens only when it changes. Null while nothing is selectable yet.</summary>
    string? FocusKey();
    FocusReadout? ReadFocus();
}
