using System;
namespace VoiceOfCards.Core;

/// <summary>Log sink set once at startup by the loader-specific entry point.</summary>
public static class Log
{
    public static Action<string> InfoSink = _ => { };
    public static Action<string> WarnSink = _ => { };
    public static Action<string> ErrorSink = _ => { };
    public static void Info(string m) => InfoSink(m);
    public static void Warn(string m) => WarnSink(m);
    public static void Error(string m) => ErrorSink(m);
}
