using Il2CppUIFramework;
namespace VoiceOfCards.Game;

internal static class GameScenes
{
    public static BaseScene? Active => BaseSceneManager.Instance()?.GetActive();
    /// <summary>The scene's class name. BaseScene.GetName() is empty for most scenes, so it cannot identify them.</summary>
    public static string ActiveName => Active?.GetIl2CppType()?.Name ?? "";
}
