using Il2CppCardAnalogica;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>The card with the next objective, which the player calls up on the map with the game's own key (E).</summary>
internal sealed class ObjectiveReader : IScreenReader
{
    public string Id => "objective";
    private static NextQuestCard? Card => GameInstance.Singleton?.NextQuestCard;
    public bool IsActive(string scene) => GameScenes.Active?.TryCast<FieldScene3D>()?.state.ToString() == "NextQuest" && Card != null;

    // the component's own text fields stay empty: the words are on the card it lays down
    private static System.Collections.Generic.List<string> Lines => CardText.Read(Card!.gameObject);
    public string? FocusKey() { var l = Lines; return l.Count < 2 ? null : string.Join("\n", l); }
    public FocusReadout? ReadFocus() => new(CardText.Sentences(Lines));
}
