using System;
using System.Collections.Generic;
namespace VoiceOfCards.Game;

/// <summary>Finds a type by exact full name. Never use AccessTools.TypeByName in this project: on a miss it walks
/// every type of every interop assembly on the main thread and freezes the game for seconds.</summary>
internal static class TypeLookup
{
    private static readonly Dictionary<string, Type?> Cache = new();
    public static Type? Find(string fullName)
    {
        if (Cache.TryGetValue(fullName, out var t)) return t;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            if (!a.IsDynamic && (t = a.GetType(fullName, false)) != null) break;
        return Cache[fullName] = t;
    }
}
