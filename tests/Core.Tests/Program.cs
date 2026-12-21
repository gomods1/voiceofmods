using System;
using System.Collections.Generic;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Config;
using VoiceOfCards.Core.Speech;
using VoiceOfCards.Core.Text;

var failures = 0; var count = 0;
void Eq<T>(T want, T got, string what)
{
    count++;
    if (EqualityComparer<T>.Default.Equals(want, got)) return;
    failures++; Console.WriteLine($"FAIL {what}\n  want: {want}\n  got:  {got}");
}

// Text cleanup
Eq("", TextCleaner.Clean(null), "null text");
Eq("Hello there", TextCleaner.Clean("<color=#ff0000>Hello</color>  <b>there</b>"), "tags");
Eq("20G +3 -1 8/50", TextCleaner.Clean("20<size=80%>Ｇ</size> ＋3 －1 8／50"), "full-width numbers and signs");
Eq("「勇者」！", TextCleaner.Clean("「勇者」！"), "Japanese punctuation stays");
Eq("ATK down. Decreases ATK.", TextCleaner.Clean("【ATK ↓】@Decreases ATK."), "a condition with an arrow");
Eq("Attaque up", TextCleaner.Clean("Attaque ↑"), "an arrow behind a value");
Eq("「↑この先、道」", TextCleaner.Clean("「↑この先、道」"), "an arrow on a signpost stays");
Eq("毒。毎ターンダメージ。", TextCleaner.Clean("【毒】@毎ターンダメージ。").Replace("。 ", "。"), "a Japanese condition");
Eq("Veneno", TextCleaner.Clean("【Veneno】"), "a condition alone");
Eq("¿Ir a Cueva subterr, 4.o sótano?", TextCleaner.Clean("¿Ir a Cueva subterr/4.o sótano?"), "slash inside a place name");
Eq("PV 21/21, 20/12/2026, 5 km/h y/o", TextCleaner.Clean("PV 21/21, 20/12/2026, 5 km/h y/o"), "other slashes stay");
Eq("5 < 6 and 7 > 3", TextCleaner.Clean("5 < 6 and 7 > 3"), "comparison signs are not tags");
Eq("Una puerta de hierro se levanta ante vosotros. ¿Qué queréis hacer?", TextCleaner.Clean("Una puerta de hierro se levanta\nante vosotros.\n¿Qué queréis hacer?"), "hard wrap vs sentence end");
Eq("Attack. Deals 5 damage", TextCleaner.Clean("Attack\r\nDeals 5 damage"), "new thought gets a pause");
Eq("Puerta de Nilla", TextCleaner.Clean("Puerta de\nNilla"), "wrap before a proper name");
Eq("竜の島と世界", TextCleaner.Clean("竜の島\nと世界"), "Japanese lines join without a space");
Eq("Veneno. Cada vez que te mueves", TextCleaner.Clean("【Veneno】@Cada vez que te mueves"), "name of a condition");
Eq("Inicio del juego. ¿Quieres jugar?", TextCleaner.Clean("Inicio del juego\n¿Quieres jugar?"), "a question under a title");
Eq("Y ahora ¿qué hacemos?", TextCleaner.Clean("Y ahora\n¿qué hacemos?"), "a question inside a sentence");
Eq("Miembro de la Orden Blanca", TextCleaner.Title("Miembro de la Orden\nBlanca"), "a title broken over two lines");
Eq("白の騎士", TextCleaner.Title("白の\n騎士"), "a Japanese title gets no space");
Eq("竜", TextCleaner.Clean("<r=りゅう>竜</r>"), "ruby text");
Eq("Press to go", TextCleaner.Clean("Press <sprite name=\"A\"> to go"), "sprites");

Eq("¿Con quién tengo el gusto? ¿Quién soy yo?", TextCleaner.Clean("¿Con quién tengo el gusto?\n¿Quién soy yo?"), "title that is a question");
Eq("Mostrar subtítulos. Has activado los subtítulos.", TextCleaner.Clean("Mostrar subtítulos\nHas activado\nlos subtítulos."), "title, then wrapped text");

// Buffers
var m = new BufferManager();
Eq(null, m.Switch(1), "all buffers empty");
m.Events.Add("old"); m.Events.Add("new");
Eq("buffer.events", m.Switch(1)!.Name, "skips empty buffers");
Eq("new", m.Deeper().Line, "events: first press reads the newest");
Eq("old", m.Deeper().Line, "events: second press");
Eq(("old", true), (m.Deeper().Line!, true), "events: end repeats");
m.Events.Add("newest");
Eq("old", m.Events.Current, "adding keeps the reader's place");
m.SetFocus(new FocusReadout("Sword", "Attack 5", "", null, "Price 100"));
Eq("buffer.focus", m.CurrentBuffer.Name, "focus becomes current");
Eq("Attack 5", m.Deeper().Line, "focus: first press reads the first detail, not the name");
Eq("Price 100", m.Deeper().Line, "blank details are skipped");
Eq(true, m.Deeper().AtEdge, "focus end");
m.TowardTop();
Eq("Sword", m.TowardTop().Line, "back to the name");
Eq(("Sword", true), (m.TowardTop().Line!, m.TowardTop().AtEdge), "top repeats the name");
m.SetFocus(new FocusReadout("Bought", "Gold 1000", "Items 4")); m.Deeper(); m.RefreshFocus(new FocusReadout("Bought", "Gold 960", "Items 5"));
Eq("Gold 960", m.Focus.Current, "a refreshed value is read at the same place");
Eq("Items 5", m.Deeper().Line, "and reading goes on from there");
m.SetFocus(new FocusReadout("Shield"));
Eq(("Shield", true), m.Deeper() is var d ? (d.Line!, d.AtEdge) : default, "nothing left of the previous focus");
var b = new AnnouncementBuffer("x", max: 3); for (var i = 0; i < 9; i++) b.Add($"{i}");
Eq(3, b.Count, "size limit"); Eq("8", b.Deeper().Line, "limit drops the oldest");

// Speech
var fake = new Fake(); var clock = new DateTime(2026, 1, 1);
var sp = new SpeechOutput(fake, m = new BufferManager(), () => clock);
var heard = new List<string>(); sp.Spoken += heard.Add;
sp.Say("  "); Eq(0, heard.Count, "blank is never spoken");
sp.Say("focus"); sp.SayEvent("<b>event</b>");
Eq("focus|event", string.Join("|", fake.Said), "order and cleanup"); Eq(1, m.Events.Count, "only events are kept");
fake.Error = "gone"; sp.Say("a"); sp.Say("b"); Eq(1, fake.Reconnects, "reconnects are rate limited");
clock = clock.AddSeconds(5); sp.Say("c"); Eq(2, fake.Reconnects, "retries later");
new SpeechOutput(null, m).Say("no voice"); count++;
{
    var quiet = new Fake(); var bm = new BufferManager(); var so = new SpeechOutput(quiet, bm); var left = ""; so.Voiced += t => left = t; so.LeaveToVoice("The narrator says this");
    Eq((0, "The narrator says this", "The narrator says this", 1), (quiet.Said.Count, so.LastSpoken, left, bm.Events.Count), "a line left to the voice is kept, not said");
}

// Strings
var warned = new List<string>(); Log.WarnSink = warned.Add;
var s = new Strings(new() { ["en"] = new() { ["pos"] = "{n} of {total}", ["only"] = "English only" }, ["es"] = new() { ["pos"] = "{n} de {total}" } });
Eq("2 of 5", s.Get("pos", "n", 2, "total", 5), "English"); s.Use("es");
Eq("2 de 5", s.Get("pos", "n", 2, "total", 5), "Spanish");
Eq("English only", s.Get("only"), "falls back to English"); Eq(1, warned.Count, "and logs it"); s.Get("only"); Eq(1, warned.Count, "once");
Eq("nope", s.Get("nope"), "unknown key"); Eq(false, s.Use("xx"), "unknown language"); Eq("en", s.Language, "unknown language uses English");

// Settings
var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "voc-tests-" + Guid.NewGuid()); var file = System.IO.Path.Combine(dir, "settings.txt"); warned.Clear();
var set = new ModSettings(file); Eq("first", set.Pictures.Value, "default"); Eq(false, System.IO.File.Exists(file), "nothing written by looking");
set.Set(set.Pictures, 2); set.Set(set.Movies, 1); set.Set(set.Movies, 7);
var again = new ModSettings(file); Eq("never", again.Pictures.Value, "kept"); Eq(false, again.Movies.On, "kept too, impossible value ignored"); Eq(true, again.Sight.On, "untouched"); Eq("voice", again.Voiced.Value, "untouched too");
System.IO.File.WriteAllLines(file, new[] { "pictures=always", "movies=maybe", "nonsense", "" }); again = new ModSettings(file);
Eq("always", again.Pictures.Value, "good line read"); Eq(true, again.Movies.On, "bad value: default"); Eq(2, warned.Count, "bad lines reported"); again.Reset(); Eq("first", new ModSettings(file).Pictures.Value, "reset is kept");
var seen = new SeenList(System.IO.Path.Combine(dir, "seen.txt")); Eq(true, seen.FirstTime("a"), "first"); Eq(false, seen.FirstTime("a"), "second");
seen = new SeenList(System.IO.Path.Combine(dir, "seen.txt")); Eq(false, seen.FirstTime("a"), "after a restart"); Eq(true, seen.FirstTime("b"), "something else"); System.IO.Directory.Delete(dir, true);

Console.WriteLine($"{count - failures}/{count} checks passed"); return failures;

sealed class Fake : ISpeechBackend
{
    public List<string> Said = new(); public string? Error; public int Reconnects;
    public string Name => "fake";
    public string? Output(string t) { if (Error == null) Said.Add(t); return Error; }
    public bool Reconnect() { Reconnects++; return true; }
    public void Shutdown() { }
}
