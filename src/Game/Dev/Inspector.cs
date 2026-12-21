#if DEV
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes;
namespace VoiceOfCards.Game.Dev;

/// <summary>Reads live game objects by path, e.g. "GameInstance.Singleton.CurrentSlot" or "MainMenu.Instance.inputHandler *".
/// Objects are always shown as their real type. Only properties, fields and zero-argument methods; it never assigns.</summary>
internal static class Inspector
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
    private static readonly string[] Spaces = { "Il2CppCardAnalogica.", "Il2CppUIFramework.", "Il2CppAlim.", "Il2Cpp.", "UnityEngine.", "" };

    public static string Read(string query)
    {
        var all = query.EndsWith(" *"); if (all) query = query[..^2];
        var parts = query.Split('.'); Type? type = null; var i = 0;
        for (; i < parts.Length && type == null; i++) type = Find(string.Join(".", parts.Take(i + 1)));
        if (type == null) return "no such type";
        object? o = null;
        for (; i < parts.Length; i++)
        {
            var name = parts[i]; int? index = null; var br = name.IndexOf('[');
            if (br >= 0) { index = int.Parse(name[(br + 1)..^1]); name = name[..br]; }
            o = Member(o?.GetType() ?? type, o, name);
            if (index is { } n && o != null) o = o.GetType().GetProperty("Item")!.GetValue(o, new object[] { n });
            o = Real(o); if (o == null) return $"null at {name}";
        }
        return all && o != null ? Dump(o) : Show(o ?? type);
    }

    public static Type? Find(string name) => Spaces.Select(s => TypeLookup.Find(s + name.Replace('/', '+'))).FirstOrDefault(t => t != null);

    private static object? Member(Type t, object? o, string name)
    {
        if (t.GetProperty(name, All) is { } p) return p.GetValue(o);
        if (t.GetField(name, All) is { } f) return f.GetValue(o);
        if (t.GetMethod(name, All, null, Type.EmptyTypes, null) is { } m) return m.Invoke(o, null);
        throw new MissingMemberException(t.Name, name);
    }

    /// <summary>The proxy for the object's real class, not for the declared one.</summary>
    public static object? Real(object? o)
    {
        if (o is not Il2CppObjectBase b || b.Pointer == IntPtr.Zero) return o is Il2CppObjectBase ? null : o;
        var full = new Il2CppSystem.Object(b.Pointer).GetIl2CppType().FullName;
        var t = TypeLookup.Find("Il2Cpp" + full) ?? TypeLookup.Find("Il2Cpp." + full) ?? TypeLookup.Find(full);
        return t == null || t.IsArray || t == o.GetType() || t.IsGenericTypeDefinition ? o : Activator.CreateInstance(t, b.Pointer);
    }

    private static string Show(object? o)
    {
        if (o == null) return "null";
        if (o is System.Collections.IEnumerable all and not string && o.GetType().Name.StartsWith("Il2CppStructArray")) return string.Join(" ", all.Cast<object>());
        var n = o.GetType().GetProperty("Count", All)?.GetValue(o);
        return o is Il2CppObjectBase ? $"{o.GetType().Name}{(n != null ? $" count={n}" : "")} {Safe(() => o.ToString())}" : o.ToString() ?? "";
    }

    private static string Dump(object o)
    {
        var b = new StringBuilder(Show(o)).Append('\n'); var seen = new HashSet<string>();
        for (var t = o.GetType(); t != null && t.Namespace is { } ns && !ns.StartsWith("UnityEngine") && !ns.StartsWith("Il2CppInterop") && !ns.StartsWith("Il2CppSystem") && !ns.StartsWith("System"); t = t.BaseType)
            foreach (var p in t.GetProperties(All | BindingFlags.DeclaredOnly).Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && seen.Add(p.Name)))
                b.Append("  ").Append(p.Name).Append(" = ").Append(Safe(() => Show(Real(p.GetValue(p.GetMethod!.IsStatic ? null : o))))).Append('\n');
        return b.ToString();
    }

    private static string Safe(Func<string?> f) { try { return f() ?? "null"; } catch (Exception e) { return "<" + (e.InnerException ?? e).GetType().Name + ">"; } }
}
#endif
