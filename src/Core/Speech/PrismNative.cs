using System;
using System.Runtime.InteropServices;
using System.Text;
namespace VoiceOfCards.Core.Speech;

/// <summary>Prism C API (cdecl, UTF-8, one-byte bool). Pointers it returns belong to the library.</summary>
internal static class PrismNative
{
    private const string Dll = "prism";
    private const CallingConvention C = CallingConvention.Cdecl;
    [DllImport(Dll, CallingConvention = C)] internal static extern IntPtr prism_init(IntPtr cfg);
    [DllImport(Dll, CallingConvention = C)] internal static extern void prism_shutdown(IntPtr ctx);
    [DllImport(Dll, CallingConvention = C)] internal static extern IntPtr prism_registry_create_best(IntPtr ctx);
    [DllImport(Dll, CallingConvention = C)] internal static extern void prism_backend_free(IntPtr backend);
    [DllImport(Dll, CallingConvention = C)] internal static extern IntPtr prism_backend_name(IntPtr backend);
    [DllImport(Dll, CallingConvention = C)] internal static extern ulong prism_backend_get_features(IntPtr backend);
    [DllImport(Dll, CallingConvention = C)] internal static extern int prism_backend_speak(IntPtr backend, byte[] utf8, [MarshalAs(UnmanagedType.I1)] bool interrupt);
    [DllImport(Dll, CallingConvention = C)] internal static extern int prism_backend_output(IntPtr backend, byte[] utf8, [MarshalAs(UnmanagedType.I1)] bool interrupt);
    [DllImport(Dll, CallingConvention = C)] internal static extern IntPtr prism_error_string(int error);

    internal static byte[] Utf8Z(string s)
    {
        var bytes = new byte[Encoding.UTF8.GetByteCount(s) + 1];
        Encoding.UTF8.GetBytes(s, 0, s.Length, bytes, 0);
        return bytes;
    }
}
