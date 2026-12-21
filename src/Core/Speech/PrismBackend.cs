using System;
using System.IO;
using System.Runtime.InteropServices;
namespace VoiceOfCards.Core.Speech;

public sealed class PrismBackend : ISpeechBackend
{
    private const ulong SupportsOutput = 1UL << 5;
    private readonly IntPtr _ctx;
    private IntPtr _backend;
    private bool _output;
    public string Name { get; private set; } = "none";

    private PrismBackend(IntPtr ctx) { _ctx = ctx; }

    public static PrismBackend? TryCreate(string dllPath)
    {
        if (!File.Exists(dllPath)) { Log.Error($"prism.dll not found at {dllPath}"); return null; }
        try
        {
            var module = NativeLibrary.Load(dllPath);
            NativeLibrary.SetDllImportResolver(typeof(PrismNative).Assembly, (name, _, _) => name == "prism" ? module : IntPtr.Zero);
            var ctx = PrismNative.prism_init(IntPtr.Zero);
            if (ctx == IntPtr.Zero) { Log.Error("prism_init failed"); return null; }
            var b = new PrismBackend(ctx);
            if (!b.Reconnect()) Log.Warn("No screen reader or voice found yet");
            return b;
        }
        catch (Exception e) { Log.Error($"prism.dll could not be loaded: {e.Message}"); return null; }
    }

    public bool Reconnect()
    {
        if (_backend != IntPtr.Zero) { PrismNative.prism_backend_free(_backend); _backend = IntPtr.Zero; }
        _backend = PrismNative.prism_registry_create_best(_ctx);
        if (_backend == IntPtr.Zero) { Name = "none"; return false; }
        Name = Marshal.PtrToStringUTF8(PrismNative.prism_backend_name(_backend)) ?? "unknown";
        _output = (PrismNative.prism_backend_get_features(_backend) & SupportsOutput) != 0;
        return true;
    }

    public string? Output(string text)
    {
        if (_backend == IntPtr.Zero) return "no backend";
        var utf8 = PrismNative.Utf8Z(text);
        var r = _output ? PrismNative.prism_backend_output(_backend, utf8, false) : PrismNative.prism_backend_speak(_backend, utf8, false);
        return r == 0 ? null : Marshal.PtrToStringUTF8(PrismNative.prism_error_string(r)) ?? $"error {r}";
    }

    public void Shutdown()
    {
        if (_backend != IntPtr.Zero) PrismNative.prism_backend_free(_backend);
        _backend = IntPtr.Zero;
        PrismNative.prism_shutdown(_ctx);
    }
}
