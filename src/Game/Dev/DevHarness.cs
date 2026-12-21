#if DEV
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Il2CppTMPro;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core;
namespace VoiceOfCards.Game.Dev;

/// <summary>Test harness, Debug builds only. Takes one-line commands on the pipe "voc-GAME" and answers on it.
/// The pipe thread never touches the game: commands run on the main thread in Pump().</summary>
internal static class DevHarness
{
    private static readonly ConcurrentQueue<(string Line, TaskCompletionSource<string> Done)> Queue = new();
    private static readonly ConcurrentQueue<string> Spoken = new();


    public static void Start()
    {
        Application.runInBackground = true;
        ModEntry.Speech.Spoken += Spoken.Enqueue; ModEntry.Speech.Voiced += t => Spoken.Enqueue("(voice) " + t);
        new Thread(Serve) { IsBackground = true, Name = "voc-dev" }.Start();
    }

    private static void Serve()
    {
        while (true)
            try
            {
                using var pipe = new NamedPipeServerStream("voc-" + GameProfile.Id, PipeDirection.InOut, 1);
                pipe.WaitForConnection();
                using var r = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, true);
                using var w = new StreamWriter(pipe, new UTF8Encoding(false), 4096, true) { AutoFlush = true };
                while (r.ReadLine() is { } line)
                {
                    var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                    Queue.Enqueue((line, done));
                    w.WriteLine((done.Task.Wait(20000) ? done.Task.Result : "ERROR the game did not answer in 20 s").Replace("\r", "").Replace("\n", "\u001e"));
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
    }

    private static float Speed = 1;
    public static void Pump()
    {
        if (Speed != 1 && Time.timeScale == 1) Time.timeScale = Speed; // the games set it back now and then
        while (Queue.TryDequeue(out var c))
            try { c.Done.SetResult(Run(c.Line)); } catch (Exception e) { c.Done.SetResult("ERROR " + e); }
    }

    private static string Run(string line)
    {
        var a = line.Split(' ', 2); var arg = a.Length > 1 ? a[1] : "";
        switch (a[0])
        {
            case "key":
                var p = arg.Split(' ');
                InputHooksSet(Enum.Parse<ControlStatus.CommonButton>(p[0], true), p.Length > 1 ? int.Parse(p[1]) : 3);
                return "ok";
            case "shot": ScreenCapture.CaptureScreenshot(arg); return "ok";
            case "spoken": var s = new List<string>(); while (Spoken.TryDequeue(out var t)) s.Add(t); return string.Join("\n", s);
            case "state": return State();
            case "texts": return Texts(arg);
            case "guide": // the cards at the edge of the screen that show keys: every picture on them
                var gs = new System.Text.StringBuilder(); var canvas = GameObject.Find("UICanvas"); if (canvas == null) return "no canvas";
                foreach (var part in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(false)) if (Where(part.transform) is var w && w.Contains("/Ope")) gs.AppendLine($"{w} image {part.enabled} {part.sprite?.name} {part.material?.mainTexture?.name}");
                foreach (var part in canvas.GetComponentsInChildren<UnityEngine.UI.RawImage>(false)) if (Where(part.transform) is var w && w.Contains("/Ope")) gs.AppendLine($"{w} raw {part.enabled} {part.texture?.name}");
                foreach (var part in canvas.GetComponentsInChildren<Renderer>(false)) if (Where(part.transform) is var w && w.Contains("/Ope")) gs.AppendLine($"{w} renderer {part.enabled} {part.material?.mainTexture?.name}");
                return gs.ToString();
            case "review": ReviewKeys.Do(arg); return ModEntry.Speech.LastSpoken;
            case "help": Help.Do(arg); return ModEntry.Speech.LastSpoken;
            case "layers": return Layers();
            case "cursor": MapCursor.Do(arg); return ModEntry.Speech.LastSpoken;
            case "arrow":
                var q = arg.Split(' '); Hooks.InputHooks.FakeArrow = Enum.Parse<KeyCode>(q[0] + "Arrow", true);
                Hooks.InputHooks.FakeUntilFrame = Time.frameCount + (q.Length > 1 ? int.Parse(q[1]) : 3); return "ok";
            case "vkey": // any key by its Unity name, as the card table's own bindings see it
                var v = arg.Split(' '); Hooks.InputHooks.FakeArrow = Enum.Parse<KeyCode>(v[0], true);
                Hooks.InputHooks.FakeUntilFrame = Time.frameCount + (v.Length > 1 ? int.Parse(v[1]) : 3); return "ok";
            case "pad": var pk = arg.Split(' '); Pad.Fake = Enum.Parse<Pad.Key>(pk[0], true); Pad.FakeUntilFrame = Time.frameCount + (pk.Length > 1 ? int.Parse(pk[1]) : 4); return "ok"; // the gamepad as the mod sees it
            case "speed": Speed = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); Time.timeScale = Speed; return "speed " + arg; // to get somewhere quickly; never while judging speech
            case "opentable": // from the title menu; the entry is grey until the story has shown a game room, so that flag is set first
                var flags = Il2CppCardAnalogica.MultiSystemInfo.Instance(); flags.CardMultiFlagDictionary[(int)Il2CppCardAnalogica.MultiSystemInfo.CardMultiFlagKey.CARD_MULTI_FLAG_KEY_NOTIFY_OPEN_MULTI] = true;
                GameScenes.Active!.TryCast<Il2CppCardAnalogica.TitleScene>()!.view.OpenMulti(); return $"open {flags.IsNotifyMultiOpen()}";
            case "goto": return Cheat.Go(arg);
            case "effect": return Cheat.Effect(arg);
            case "force": return Cheat.Force(arg);
            case "words": ModEntry.TestWords = arg == "game" ? null : arg; ModEntry.Speak(ModEntry.TestWords ?? Il2CppCardAnalogica.GameSystemInfo.Instance().Language); return "words " + ModEntry.Text.Language;
            case "cheat": Cheat.On = arg == "on"; return "cheat " + arg;
            case "skills": return Skills();
            case "arrows": Hooks.InputHooks.ArrowsOff = arg == "off"; return "arrow fix " + arg;
            case "tables": return Tables(arg);
            case "cards": return MapCards(arg);
            case "weather": return Cheat.Weather(arg);
            case "show": return Cheat.Show(arg);
            case "ending": return Cheat.Ending(arg);
            case "encounter": return Cheat.Encounter();
            case "join": return Cheat.Join(arg);
            case "allrules": return Cheat.AllRules();
            case "album": return Cheat.Album();
            case "fight": return Fights.Next(arg, Cheat.Patches!);
            case "fights": return Fights.List(arg);
            case "events": return Events.Write(arg);
            case "layouts": return Events.Layouts(arg);
            case "get": return Inspector.Read(arg);
            case "submit": // what Enter does in the game's text box, without needing the front window
                var field = InputTextManager.Instance()?.inputPlatform?.inputTMPView?.GetComponent<TMP_InputField>();
                if (field == null) return "no text box"; if (arg.Length > 0) field.text = arg; else field.DeactivateInputField(); return "ok"; // with words: types them
            case "fsm": return Machines(arg);
            case "movie": // movie ID: the three calls of EventCmdMoviePlay; movie end: its clean-up
                var mm = Il2CppCardAnalogica.MovieManager.Instance();
                if (arg == "end") { mm.CleanupMovieScene(); return "ok"; }
                mm.PrepareSwitchScene(int.Parse(arg), false); mm.CreateMovieView(GameScenes.Active, false); mm.MovieSceneSwitch(); return "ok";
            case "movies": // the game's own list of videos
                var list = Il2CppCardAnalogica.MovieMstList.Instance().GetList(); var names = new List<string>();
                for (var i = 0; i < list.Count; i++) names.Add($"{list[i].MovieID} {list[i].MovieName}");
                return string.Join("\n", names);
            case "quit": Application.Quit(); return "ok";
            default: return "ERROR unknown command";
        }
    }

    private static void InputHooksSet(ControlStatus.CommonButton b, int frames)
    { Hooks.InputHooks.Injected = b; Hooks.InputHooks.InjectedUntilFrame = Time.frameCount + frames; }

    private static string State()
    {
        return $"frame={Time.frameCount} scene={GameScenes.ActiveName} screen={ModEntry.Router.Current} size={Screen.width}x{Screen.height} focus={Application.isFocused}";
    }

    /// <summary>Every event card with each way of telling whether it can be seen, to compare with a screenshot.</summary>
    private static string Layers()
    {
        var b = new StringBuilder(); var layers = Il2CppCardAnalogica.GameInstance.Singleton?.engine?.GraphicManager?.layers;
        for (var i = 0; layers != null && i < layers.Count; i++)
        {
            var l = layers[i]; b.Append(l.transform.GetSiblingIndex()).Append(' ').Append(l.name).Append(" cam=").Append(l.Camera == null ? "null" : l.Camera.name).Append(" option=").Append(Screens.ChoiceReader.IsOption(l.name));
            foreach (var t in l.GetComponentsInChildren<TMP_Text>(false))
            {
                var r = t.GetComponent<Renderer>(); if (string.IsNullOrWhiteSpace(t.text)) continue;
                b.Append("\n   ").Append(t.name).Append(" drawn=").Append(r == null ? "no renderer" : r.isVisible.ToString());
                foreach (var c in Camera.allCameras) { var p = c.WorldToViewportPoint(t.transform.position); b.Append($" {c.name}({p.x:0.00},{p.y:0.00})"); }
                b.Append(" '").Append(t.text.Replace("\n", " ")).Append('\'');
            }
            b.Append('\n');
        }
        return b.ToString();
    }

    /// <summary>Writes the card table and the interface texts to a folder in re/ (game data: never shipped).</summary>
    /// <summary>Every card of the map that is not hidden: number, column, row, stack, what it is. "all" lists the hidden ones too.</summary>
    private static string MapCards(string arg)
    {
        var s = GameScenes.Active?.TryCast<Il2CppCardAnalogica.FieldScene3D>(); if (s?.mapInfo == null) return "not on a map";
        var b = new StringBuilder($"map {s.mapInfo.MapID}, piece on {s.playerInfo.CurrentMapCardID}\n"); var l = s.mapInfo.GetCardInfoList();
        for (var i = 0; i < l.Count; i++)
            if (l[i] is { } c && (arg == "all" || (c.IsActive() && !c.Invisible)))
            {
                var m = Il2CppCardAnalogica.CardMstList.Instance()?.Get(c.FrontImageMstID != 0 ? c.FrontImageMstID : c.CardMstID)?.TryCast<Il2CppCardAnalogica.CardMst>();
                b.Append($"{c.MapCardID}\t{c.MapX / Math.Max(1, c.GetCardWidth()):0.##}\t{c.MapY / Math.Max(1, c.GetCardHeight()):0.##}\t{c.OverlapIndex}\t{(c.IsBack() ? "back" : "front")}{(c.NotPass ? " wall" : "")}{(c.IsActive() ? "" : " off")}{(c.Invisible ? " hidden" : "")}\t{m?.TextureTable}\t{Screens.FieldReader.Name(c)}\n");
            }
        return b.ToString().TrimEnd('\n').Replace('\n', '\x1e');
    }
    private static string Tables(string folder)
    {
        var text = Il2CppCardAnalogica.TextManager.Instance();
        string Clean(string? s) => (s ?? "").Replace("\t", " ").Replace("\r", "").Replace("\n", "\\n");
        var cards = new StringBuilder("id\ttype\tcategory\tname\tdescription\tground\ttable\teffect\tback\n");
        var e = Il2CppCardAnalogica.CardMstList.Instance().dict.GetEnumerator(); var n = 0;
        while (e.MoveNext())
        {
            var c = e.Current.Value.TryCast<Il2CppCardAnalogica.CardMst>(); if (c == null) continue; n++;
            cards.Append(string.Join("\t", c.CardMstID, c.CardType, c.CardCategoryType,
                Clean(text.CategoryGet(Il2CppCardAnalogica.TextManager.Category.CardName, c.CardNameTextID, null)),
                Clean(text.CategoryGet(Il2CppCardAnalogica.TextManager.Category.CardDesc, c.CardDescTextID, null)),
                c.TextureTableGround, c.TextureTable, c.TextureEffect, c.TextureBack)).Append('\n');
        }
        File.WriteAllText(Path.Combine(folder, "cards.tsv"), cards.ToString());
        var texts = new StringBuilder(); var m = 0; var d = text.textList.GetEnumerator();
        while (d.MoveNext()) { m++; texts.Append(d.Current.Key).Append('\t').Append(Clean(d.Current.Value)).Append('\n'); }
        File.WriteAllText(Path.Combine(folder, "texts.tsv"), texts.ToString());
        return $"{n} cards, {m} texts";
    }

    /// <summary>The card game's own lists: every effect, the playing cards that carry one, and the event cards.</summary>
    private static string Skills()
    {
        var b = new StringBuilder(); string C(string? s) => VoiceOfCards.Core.Text.TextCleaner.Clean(s);
        var d = Il2CppCardAnalogica.CMG_SkillMstList.Instance().dict.GetEnumerator();
        while (d.MoveNext()) if (d.Current.Value.TryCast<Il2CppCardAnalogica.CMG_SkillMst>() is { } s) b.Append($"skill {s.MstID} {s.SkillType}: {C(s.Title)} | {C(s.Message)}\n");
        d = Il2CppCardAnalogica.CMG_PlayingCardMstList.Instance().dict.GetEnumerator();
        while (d.MoveNext()) if (d.Current.Value.TryCast<Il2CppCardAnalogica.CMG_PlayingCardMst>() is { MultiSkillMstID: > 0 } p) b.Append($"card {p.MstID} number {p.Num} suit {p.Suit} term {p.MultiSkillTerm} skill {p.MultiSkillMstID} name {p.CardNameTextID}\n");
        return b.ToString();
    }

    /// <summary>The PlayMaker machines that are running, the state each one is in and what that state waits for.</summary>
    private static string Machines(string filter)
    {
        var b = new StringBuilder();
        foreach (var f in UnityEngine.Object.FindObjectsOfType<Il2Cpp.PlayMakerFSM>())
        {
            if (filter.Length > 0 && !f.name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
            if (filter.Length == 0 && f.ActiveStateName == "Initialize") continue; // idle cards, only listed when asked for by name
            b.Append(f.name).Append(" enabled=").Append(f.enabled); Machine(b, f.Fsm, 1);
        }
        return b.ToString();
    }

    private static void Machine(StringBuilder b, Il2CppHutongGames.PlayMaker.Fsm? f, int depth)
    {
        if (f == null || depth > 5 || (depth > 1 && f.ActiveState == null)) return;
        b.Append(" [").Append(f.Name).Append("] state=").Append(f.ActiveStateName).Append(':');
        var actions = f.ActiveState?.Actions;
        for (var i = 0; actions != null && i < actions.Length; i++) b.Append(' ').Append(actions[i].GetIl2CppType().Name).Append(actions[i].Finished ? "(done)" : "");
        b.Append('\n'); var subs = f.SubFsmList;
        for (var i = 0; subs != null && i < subs.Count; i++) { b.Append(' ', depth * 3); Machine(b, subs[i], depth + 1); }
    }

    private static string Where(Transform t) { var path = t.name; for (var x = t.parent; x != null; x = x.parent) path = x.name + "/" + path; return path; }
    private static string Texts(string filter)
    {
        var b = new StringBuilder();
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(t.text)) continue;
            var path = t.name; for (var x = t.transform.parent; x != null; x = x.parent) path = x.name + "/" + path;
            if (filter.Length == 0 || path.Contains(filter, StringComparison.OrdinalIgnoreCase)) b.Append(path).Append(" = ").Append(t.text.Replace("\n", "\\n")).Append('\n');
        }
        return b.ToString();
    }
}
#endif
