using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game;

/// <summary>Reads the map without moving the piece. Tab and Shift+Tab: places worth going to, nearest first. Arrows: the
/// next card that way. Home: back to the piece. Enter: walk there, with the game's own click. Escape or Backspace: close.</summary>
internal static class MapCursor
{
    private static int _at = -1; // card number under the cursor, -1 while closed
    private static int _map = -1;
    private static bool _untilReleased;
    public static bool IsOpen => _at >= 0;
    /// <summary>The key that closed the cursor must not reach the game as well.</summary>
    public static bool ClaimsKeys { get { if (_untilReleased && !Pad.Closing && !Closing.Any(Held)) _untilReleased = false; return IsOpen || _untilReleased; } }
    /// <summary>The objective may be asked for with the cursor open: the game shows it and the cursor is gone.</summary>
    public static ControlStatus.CommonButton Passes => IsOpen ? ControlStatus.CommonButton.X : ControlStatus.CommonButton.None;
    private static readonly KeyCode[] Closing = { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Escape, KeyCode.Backspace };
    // A key let go while another window is in front stays "held" in Unity for good, and so does Input.anyKey.
    private static bool Held(KeyCode k) => Application.isFocused && Input.GetKey(k);

    private static FieldScene3D? Scene => GameScenes.Active?.TryCast<FieldScene3D>();
    public static bool CanOpenNow => IsOpen || CanOpen(Scene);
    private static bool CanOpen(FieldScene3D? s) => s != null && s.state.ToString() == "MoveSelectLoop" && s.mapInfo != null && s.playerInfo != null && ModEntry.Router.Current == "field";

    public static void Update(bool ctrl)
    {
        if (Stopped && Scene is { } here && here.playerInfo != null && here.mapInfo != null) { Stopped = false; MapEvents.Tell(); MapEvents.TellLooks(here); LookAround(here); }
        if (IsOpen && (!CanOpen(Scene) || Scene!.mapID != _map)) _at = -1; // something happened on the map: the cursor is gone
        if (ctrl) return;
        var back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (Input.GetKeyDown(KeyCode.Tab)) Do(back ? "previous" : "next"); else if (Pad.Down(Pad.Key.RB)) Do("next"); else if (Pad.Down(Pad.Key.LB)) Do("previous");
        if (!IsOpen) return;
        static bool Down(KeyCode arrow, KeyCode letter) => Input.GetKeyDown(arrow) || Input.GetKeyDown(letter); // the game walks with WASD
        if (Down(KeyCode.UpArrow, KeyCode.W) || Pad.Down(Pad.Key.Up)) Do("up"); else if (Down(KeyCode.DownArrow, KeyCode.S) || Pad.Down(Pad.Key.Down)) Do("down");
        else if (Down(KeyCode.LeftArrow, KeyCode.A) || Pad.Down(Pad.Key.Left)) Do("left"); else if (Down(KeyCode.RightArrow, KeyCode.D) || Pad.Down(Pad.Key.Right)) Do("right");
        else if (Input.GetKeyDown(KeyCode.Home) || Pad.Down(Pad.Key.LStick)) Do("home"); else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Pad.Down(Pad.Key.A)) Do("walk");
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace) || Pad.Down(Pad.Key.B)) Do("close");
    }

    internal static void Do(string action)
    {
        var s = Scene; var t = ModEntry.Text; if (!CanOpen(s)) return;
        var me = s!.mapInfo.GetCardInfoByMapCardID(s.playerInfo.CurrentMapCardID); if (me == null) return;
        var here = IsOpen ? s.mapInfo.GetCardInfoByMapCardID(_at) ?? me : me;
        switch (action)
        {
            case "close": _at = -1; _untilReleased = true; ModEntry.Speech.Say(t.Get("map.closed")); return;
            case "walk": Walk(s, me, here); return;
            case "home": Show(s, me, me, null); return;
            case "next": case "previous":
                var steps = Steps(s, me); var places = Places(s, me, steps);
                if (places.Count == 0) { ModEntry.Speech.Say(t.Get("map.no_places")); return; }
                var i = places.FindIndex(p => p.MapCardID == _at);
                i = i < 0 ? (action == "next" ? 0 : places.Count - 1) : (i + (action == "next" ? 1 : places.Count - 1)) % places.Count;
                Show(s, me, places[i], t.Get("position", "n", i + 1, "total", places.Count), steps); return;
            default:
                var to = Next(s, here, action);
                if (to == null) { ModEntry.Speech.Say(t.Get("map.edge")); return; }
                Show(s, me, to, null); return;
        }
    }

    private static void Show(FieldScene3D s, MapCardInfo me, MapCardInfo c, string? place, Dictionary<int, int>? steps = null)
    {
        _at = c.MapCardID; _map = s.mapID; var t = ModEntry.Text; var name = FieldReader.Name(c); var same = c.MapCardID == me.MapCardID;
        if (c.NotPass && !c.IsBack()) name = t.Get("field.blocked", "card", name);
        var where = same ? t.Get("map.you") : Offset(me, c); steps ??= Steps(s, me);
        var way = same ? null : steps.TryGetValue(c.MapCardID, out var n) ? t.Get(n == 1 ? "map.step" : "map.steps", "count", n) + (n > 1 ? ": " + Route(s, me, c) : "") : t.Get("map.no_way");
        // a place is chosen to go to: say at once where it is; a card stepped onto only needs its name
        var r = new FocusReadout(place != null || same ? $"{name}, {where}" : name, place == null && !same ? where : null, way, place);
        ModEntry.Buffers.SetFocus(r); ModEntry.Speech.Say(r.Summary);
    }

    private static void Walk(FieldScene3D s, MapCardInfo me, MapCardInfo c)
    {
        var t = ModEntry.Text; if (c.MapCardID == me.MapCardID) { ModEntry.Speech.Say(t.Get("map.already")); return; }
        var target = c;
        // the story takes the long walks away on some maps, where every step counts: then the way is told instead
        if (!CanWalk(s, c) && !PlayerLog.Instance().isAllowJumpMoving && Steps(s, me) is { } far && far.ContainsKey(c.MapCardID))
        { _at = -1; _untilReleased = true; ModEntry.Speech.Say(t.Get("map.single", "way", Route(s, me, c))); return; }
        if (!CanWalk(s, c))
        {   // the game lets the piece go to any face-up card, and to a face-down one only from beside it
            var steps = Steps(s, me);
            target = Beside(s, c).Where(x => x.MapCardID != me.MapCardID && CanWalk(s, x) && steps.ContainsKey(x.MapCardID)).OrderBy(x => steps[x.MapCardID]).FirstOrDefault();
            if (c.NotPass && !c.IsBack() || target == null) { ModEntry.Speech.Say(t.Get("map.cannot", "card", FieldReader.Name(c))); return; }
        }
        ModEntry.Speech.Say(t.Get(target.MapCardID == c.MapCardID ? "map.walk" : "map.walk_beside", "card", FieldReader.Name(c)));
        _at = -1; _untilReleased = true; s.OnClickPlay(true, target.GetGameObject());
    }

    private static bool CanWalk(FieldScene3D s, MapCardInfo c) => !c.NotPass && List(s.MovePossibleCardInfoList).Any(x => x.MapCardID == c.MapCardID);
    /// <summary>The cards next to this one. The game names no neighbours for a wall, but a wall that lies face down must look like any other card.</summary>
    private static List<MapCardInfo> Beside(FieldScene3D s, MapCardInfo c)
    {
        float w = 1.6f * Math.Max(1, c.GetCardWidth()), h = 1.6f * Math.Max(1, c.GetCardHeight());
        return List(s.mapInfo.GetCardInfoList()).Where(n => Seen(n) && n.MapCardID != c.MapCardID && Mathf.Abs(n.MapX - c.MapX) < w && Mathf.Abs(n.MapY - c.MapY) < h
            && (n.NotPass ? Mathf.Abs(n.MapX - c.MapX) < 0.5f * w || Mathf.Abs(n.MapY - c.MapY) < 0.5f * h : List(s.mapInfo.GetAdjacentCardInfoList(n, false)).Any(x => x.MapCardID == c.MapCardID))).ToList();
    }
    private static bool Seen(MapCardInfo c) => c != null && c.IsActive() && !c.Invisible;

    /// <summary>Steps from the piece to every card it can get to over cards already face up; the unknown ends a path.</summary>
    private static Dictionary<int, int> Steps(FieldScene3D s, MapCardInfo me)
    {   // around the cards a guard sees, as long as there is such a way
        var safe = Steps(s, me, false); foreach (var (card, n) in Steps(s, me, true)) safe.TryAdd(card, n + 1000);
        return safe.ToDictionary(p => p.Key, p => p.Value % 1000);
    }
    private static Dictionary<int, int> Steps(FieldScene3D s, MapCardInfo me, bool watched, Dictionary<int, MapCardInfo>? from = null)
    {
        var d = new Dictionary<int, int> { [me.MapCardID] = 0 }; var q = new Queue<MapCardInfo>(); q.Enqueue(me);
        while (q.Count > 0)
        {
            var c = q.Dequeue(); if (c.IsBack() && c.MapCardID != me.MapCardID) continue;
            foreach (var n in List(s.mapInfo.GetAdjacentCardInfoList(c, false)))
                if (Seen(n) && !d.ContainsKey(n.MapCardID) && (n.IsBack() || !n.NotPass) && (watched || !FieldReader.Watched(n))) { d[n.MapCardID] = d[c.MapCardID] + 1; if (from != null) from[n.MapCardID] = c; q.Enqueue(n); }
        }
        return d;
    }

    /// <summary>The way to a card, as one would tell it: 2 right, 1 up, 3 right.</summary>
    private static string Route(FieldScene3D s, MapCardInfo me, MapCardInfo to)
    {
        var from = new Dictionary<int, MapCardInfo>(); if (!Steps(s, me, false, from).ContainsKey(to.MapCardID)) { from.Clear(); Steps(s, me, true, from); }
        var way = new List<MapCardInfo> { to }; while (from.TryGetValue(way[^1].MapCardID, out var c)) way.Add(c);
        way.Reverse(); var t = ModEntry.Text; var parts = new List<string>(); var last = ""; var count = 0;
        void Close() { if (count > 0) parts.Add(t.Get("map." + last, "count", count)); }
        for (var i = 1; i < way.Count; i++) { var d = FieldReader.Way(way[i - 1], way[i]); if (d != last) { Close(); last = d; count = 0; } count++; }
        Close(); if (way.Skip(1).Any(FieldReader.Watched)) parts.Add(t.Get("map.way_red"));
        return string.Join(", ", parts);
    }

    /// <summary>Exits and cards with a name of their own, as far as they are face up, the nearest face-down card, and every face-down card left over in
    /// the open: a slate of a puzzle, a corner nobody went to.</summary>
    private static List<MapCardInfo> Places(FieldScene3D s, MapCardInfo me, Dictionary<int, int> steps)
    {
        var all = List(s.mapInfo.GetCardInfoList()).Where(c => Seen(c) && c.MapCardID != me.MapCardID).ToList();
        var known = all.Where(c => FieldReader.Glows(c) || Moves(c) || (!c.IsBack() && FieldReader.IsPlace(c)));
        var dark = all.Where(c => c.IsBack() && !FieldReader.Glows(c) && !Moves(c) && steps.ContainsKey(c.MapCardID)).OrderBy(c => steps[c.MapCardID]).ToList();
        float w = Math.Max(1, me.GetCardWidth()), h = Math.Max(1, me.GetCardHeight()); var backs = all.Where(c => c.IsBack()).Select(c => (Id: c.MapCardID, X: c.MapX / w, Y: c.MapY / h)).ToList();
        bool Alone(MapCardInfo c) { var (id, x, y) = backs.Find(b => b.Id == c.MapCardID); return !backs.Any(b => b.Id != id && Math.Abs(b.X - x) + Math.Abs(b.Y - y) < 1.6f); }
        // a wall of the same blocked building is one place: the nearest of them
        float Far(MapCardInfo c) => Mathf.Abs(c.MapX - me.MapX) + Mathf.Abs(c.MapY - me.MapY);
        var blocked = known.Where(c => c.NotPass && !FieldReader.Glows(c)).GroupBy(FieldReader.Name).SelectMany(g => g.OrderBy(Far).Skip(1)).Select(c => c.MapCardID).ToHashSet();
        return known.Where(c => !blocked.Contains(c.MapCardID)).Concat(dark.Take(1)).Concat(dark.Skip(1).Where(Alone).Take(12)).OrderBy(c => steps.TryGetValue(c.MapCardID, out var n) ? n : int.MaxValue).ThenBy(Far).ToList();
    }

    private static MapCardInfo? Next(FieldScene3D s, MapCardInfo from, string way)
    {
        MapCardInfo? best = null; var least = float.MaxValue;
        foreach (var c in List(s.mapInfo.GetCardInfoList()))
        {
            if (!Seen(c) || c.MapCardID == from.MapCardID) continue;
            float x = c.MapX - from.MapX, y = c.MapY - from.MapY;
            var (along, aside) = way switch { "right" => (x, y), "left" => (-x, y), "down" => (y, x), _ => (-y, x) };
            if (along <= 0.01f || Mathf.Abs(aside) > along) continue;
            var cost = along + 2 * Mathf.Abs(aside); if (cost < least) { least = cost; best = c; }
        }
        return best;
    }

    /// <summary>Set when the piece has come to rest and its card was read.</summary>
    internal static bool Stopped;
    private static readonly Dictionary<int, string> InSight = new(); private static IntPtr _sightMap; private static int _rested = -1; private static float _arrived;
    private static readonly Dictionary<int, (float X, float Y)> Lay = new(); private static readonly HashSet<int> Movers = new();
    /// <summary>A card that has moved over this map: a guard, a monster, a snowball. Everybody at the table sees that, also while it lies face down.</summary>
    internal static bool Moves(MapCardInfo c) => Scene?.mapInfo is { } m && m.Pointer == _sightMap && Movers.Contains(c.MapCardID);

    /// <summary>Cards turn over beside the piece, events change the map and some cards walk: names what is new since the last stop.</summary>
    private static void LookAround(FieldScene3D s)
    {
        var me = s.mapInfo.GetCardInfoByMapCardID(s.playerInfo.CurrentMapCardID); if (me == null) return;
        var fresh = new List<MapCardInfo>(); var moved = new List<MapCardInfo>();
        // the scene has the number of the next map before it has its cards; a map laid out again is a new one too
        if (s.mapInfo.Pointer != _sightMap) { InSight.Clear(); Lay.Clear(); Movers.Clear(); _sightMap = s.mapInfo.Pointer; _arrived = Time.unscaledTime; }
        var first = Time.unscaledTime - _arrived < 2; // the cards of a new map are still being laid out
        foreach (var c in List(s.mapInfo.GetCardInfoList()))
        {
            if (c == null) continue;
            // a snowball waits hidden beside the map and shows when it begins to fall: hidden cards are followed too, but only told once they show
            if (!first && Lay.TryGetValue(c.MapCardID, out var was) && (was.X != c.MapX || was.Y != c.MapY) && Seen(c)) { Movers.Add(c.MapCardID); moved.Add(c); }
            if (first || Seen(c) || !Lay.ContainsKey(c.MapCardID)) Lay[c.MapCardID] = (c.MapX, c.MapY);
            if (!Seen(c) || (c.NotPass && !FieldReader.Glows(c)) || (!FieldReader.Glows(c) && (c.IsBack() || !FieldReader.IsPlace(c)))) { if (c != null) InSight.Remove(c.MapCardID); continue; }
            var name = FieldReader.Name(c); if (InSight.TryGetValue(c.MapCardID, out var old) && old == name) continue;
            InSight[c.MapCardID] = name; if (!first && c.MapCardID != me.MapCardID && c.MapCardID != _rested) fresh.Add(c);
        }
        _rested = me.MapCardID; var t = ModEntry.Text;
        // what can end the walk comes first and does not hang on the setting for places
        if (moved.Count > 0) ModEntry.Speech.SayEvent(t.Get("map.moved", "places", Nearest(me, moved, 4)));
        if (WatchedPlaces(s, me, 4, 5) is { Length: > 0 } red) ModEntry.Speech.SayEvent(red);
        fresh.RemoveAll(c => moved.Contains(c));
        if (fresh.Count > 0 && ModEntry.Settings.Sight.On) ModEntry.Speech.SayEvent(t.Get("map.sight", "places", Nearest(me, fresh, 3)));
    }

    private static string Nearest(MapCardInfo me, List<MapCardInfo> cards, int most)
    {
        var t = ModEntry.Text; var near = cards.OrderBy(c => Mathf.Abs(c.MapX - me.MapX) + Mathf.Abs(c.MapY - me.MapY)).ToList(); var places = new List<string>(); var last = "";
        foreach (var c in near.Take(most)) { var name = FieldReader.Name(c); places.Add(name == last ? Offset(me, c) : Place(me, c)); last = name; } // five guards: the name once, then only where
        if (near.Count > most) places.Add(t.Get("map.more", "count", near.Count - most));
        return string.Join("; ", places);
    }
    /// <summary>The card that shows at this place: a monster lies on ground that the game hides meanwhile.</summary>
    internal static MapCardInfo? Showing(FieldScene3D s, float x, float y) => List(s.mapInfo.GetCardInfoList()).Where(c => Seen(c) && c.MapX == x && c.MapY == y).OrderByDescending(c => c.OverlapIndex).FirstOrDefault();
    internal static string Place(MapCardInfo me, MapCardInfo c) => ModEntry.Text.Get("map.place", "card", FieldReader.Name(c), "offset", Offset(me, c));

    /// <summary>The cards with a red border: all of them for the details of the card underfoot, the near ones after each step.</summary>
    internal static string WatchedPlaces(FieldScene3D s, MapCardInfo me, int most = 20, int within = 99)
    {
        var red = List(s.mapInfo.GetCardInfoList()).Where(c => Seen(c) && FieldReader.Watched(c) && Mathf.Abs(c.MapX - me.MapX) <= within * me.GetCardWidth() && Mathf.Abs(c.MapY - me.MapY) <= within * me.GetCardHeight())
            .OrderBy(c => Mathf.Abs(c.MapX - me.MapX) + Mathf.Abs(c.MapY - me.MapY)).ToList();
        return red.Count == 0 ? "" : ModEntry.Text.Get("map.red", "places", string.Join("; ", red.Take(most).Select(c => c.MapCardID == me.MapCardID ? ModEntry.Text.Get("map.you") : Offset(me, c))));
    }

    private static string Offset(MapCardInfo me, MapCardInfo c)
    {
        var t = ModEntry.Text; var parts = new List<string>(); 
        // positions are in the game's drawing units, the player counts cards
        int x = Mathf.RoundToInt((c.MapX - me.MapX) / Math.Max(1, me.GetCardWidth())), y = Mathf.RoundToInt((c.MapY - me.MapY) / Math.Max(1, me.GetCardHeight()));
        if (x != 0) parts.Add(t.Get(x > 0 ? "map.right" : "map.left", "count", Math.Abs(x)));
        if (y != 0) parts.Add(t.Get(y > 0 ? "map.down" : "map.up", "count", Math.Abs(y)));
        return parts.Count > 0 ? string.Join(", ", parts) : t.Get("map.you");
    }

    private static List<MapCardInfo> List(Il2CppSystem.Collections.Generic.List<MapCardInfo>? l)
    { var r = new List<MapCardInfo>(); for (var i = 0; l != null && i < l.Count; i++) if (l[i] != null) r.Add(l[i]); return r; }
}
