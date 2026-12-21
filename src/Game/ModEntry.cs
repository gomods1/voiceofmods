using System;
using System.IO;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Config;
using VoiceOfCards.Core.Speech;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game;

public sealed class ModEntry : MelonMod
{
    public const string Version = "0.1.0";
    internal static string DataDir { get; private set; } = "";
    internal static BufferManager Buffers { get; } = new();
    internal static SpeechOutput Speech { get; private set; } = null!;
    internal static Strings Text { get; private set; } = null!;
    internal static ModSettings Settings { get; private set; } = null!;
    internal static SeenList Seen { get; private set; } = null!;
    private ISpeechBackend? _backend;
    private bool _active;
    internal static Screens.ScreenRouter Router { get; } = new(new Screens.ChoiceReader(), new Screens.ShopReader(), new Screens.DialogReader(), new Screens.SaveReader(), new Screens.ItemReader(), new Screens.OptionReader(), new Screens.MenuReader(), new CardTable.TableReader(), new Screens.BattleReader(), new Screens.ObjectiveReader(), new Screens.FieldReader(), new Screens.TitleReader());

    public override void OnInitializeMelon()
    {
        Log.InfoSink = LoggerInstance.Msg; Log.WarnSink = LoggerInstance.Warning; Log.ErrorSink = LoggerInstance.Error;
        DataDir = Path.Combine(MelonEnvironment.UserDataDirectory, "VoiceOfCardsAccessibility");
        Text = Strings.LoadEmbedded(typeof(ModEntry).Assembly);
        Settings = new ModSettings(Path.Combine(DataDir, "settings.txt")); Seen = new SeenList(Path.Combine(DataDir, "seen.txt"));
        _backend = PrismBackend.TryCreate(Path.Combine(DataDir, "prism.dll"));
        Speech = new SpeechOutput(_backend, Buffers);
        Speech.Spoken += t => Log.Info("Spoke: " + t); Speech.Voiced += t => Log.Info("Voiced: " + t);
        Log.Info($"{GameProfile.Title} {Application.version}, voice: {_backend?.Name ?? "none"}");
        if (Array.IndexOf(GameProfile.TestedVersions, Application.version) < 0)
        {
            Speech.Say(Text.Get("mod.unsupported", "version", Application.version));
            return;
        }
        _active = true;
        Hooks.InputHooks.Install(HarmonyInstance);
        Screens.ChoiceReader.Install(HarmonyInstance);
        StoryWatcher.Install(HarmonyInstance); Voice.Install(HarmonyInstance); Pictures.Install(HarmonyInstance); Motions.Install(HarmonyInstance); DiceWatcher.Install(HarmonyInstance);
        Screens.MenuReader.Install(HarmonyInstance); OptionsTab.Install(HarmonyInstance);
        Screens.FieldReader.Install(HarmonyInstance); MapEvents.Install(HarmonyInstance);
        BattleWatcher.Install(HarmonyInstance);
        BattleResultWatcher.Install(HarmonyInstance);
        CardTable.TableWatcher.Install(HarmonyInstance);
        ReviewKeys.Install();
#if DEV
        Dev.DevHarness.Start();
        Dev.Cheat.Install(HarmonyInstance);
#endif
    }

    public override void OnUpdate()
    {
        if (!_active) return;
#if DEV
        Dev.DevHarness.Pump(); Dev.Cheat.Update();
#endif
        FollowLanguage();
        ReviewKeys.Update();
        StoryWatcher.Update();
        MapEvents.Update(); EndingWatcher.Update(); DiceWatcher.Update();
        MovieWatcher.Update();
        BattleWatcher.Update();
        CardTable.TableWatcher.Update();
        BattleResultWatcher.Update();
        NameEntryWatcher.Update();
        PartyStatus.Update();
        Router.Update();
    }

    /// <summary>The mod speaks the language of the game's texts, and changes with it.</summary>
    private void FollowLanguage()
    {
        if (!_greeted && (_language.Length > 0 || Time.unscaledTime > 15)) { _greeted = true; Speech.Say(Text.Get("mod.loaded")); } // in the right language, which is known a moment after the start
        if (Time.frameCount % 10 != 0 || Il2CppCardAnalogica.GameSystemInfo.Instance()?.Language is not { Length: > 0 } now) return;
        if (now != _heard) { _heard = now; _heardAt = Time.unscaledTime; return; } // before its settings are read, the game says Japanese for a moment
        if (now == _language || Time.unscaledTime - _heardAt < 1) return;
        _language = now; Speak(Words(now)); Log.Info($"Language: {now}, mod speaks {Text.Language}");
    }
    internal static void Speak(string language)
    {
        Text.Use(language); Core.Text.TextCleaner.Up = Text.Get("sign.up"); Core.Text.TextCleaner.Down = Text.Get("sign.down");
    }
#if DEV
    internal static string? TestWords; // the test tools look for the mod's English words, whatever the game speaks
    private static string Words(string game) => TestWords ?? game;
#else
    private static string Words(string game) => game;
#endif
    private string _language = "", _heard = ""; private float _heardAt; private bool _greeted;

    public override void OnDeinitializeMelon() => _backend?.Shutdown();
}
