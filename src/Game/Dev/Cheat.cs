#if DEV
using Il2CppCardAnalogica;
namespace VoiceOfCards.Game.Dev;

/// <summary>Debug builds only: short fights that cannot be lost, to reach later parts of a story. Off unless the harness asks for it.</summary>
internal static class Cheat
{
    public static bool On;
    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(BattleUnit), nameof(BattleUnit.DecCurrentHp), prefix: BeforeDamage);
    private static void BeforeDamage(BattleUnit __instance, ref int __5) { if (On) __5 = __instance.IsPlayer() ? 0 : 999; }
}
#endif
