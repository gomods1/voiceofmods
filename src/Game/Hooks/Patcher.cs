using System;
using System.Reflection;
using HarmonyLib;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game.Hooks;

/// <summary>Installs one patch at a time; a failure is logged and never takes the rest down.</summary>
internal static class Patcher
{
    public static bool Try(HarmonyLib.Harmony h, Type target, string method, Delegate? prefix = null, Delegate? postfix = null, Type[]? args = null)
    {
        var name = $"{target.Name}.{method}";
        try
        {
            MethodBase? m = args == null ? AccessTools.Method(target, method) : AccessTools.Method(target, method, args);
            if (m == null) { Log.Warn($"Patch target not found: {name}"); return false; }
            h.Patch(m, prefix == null ? null : new HarmonyMethod(prefix.Method), postfix == null ? null : new HarmonyMethod(postfix.Method));
            Log.Info($"Patched {name}");
            return true;
        }
        catch (Exception e) { Log.Error($"Patch failed: {name}: {e.Message}"); return false; }
    }

    /// <summary>Every hook body runs inside this, so an error in the mod never breaks the game.</summary>
    public static void Guard(string where, Action body)
    {
        try { body(); } catch (Exception e) { Log.Error($"{where}: {e}"); }
    }
}
