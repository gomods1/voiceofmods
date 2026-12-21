using VoiceOfCards.Core;
using System.Collections.Generic;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Core.Text;
namespace VoiceOfCards.Game.Screens;

/// <summary>The board of face-up and face-down cards the player walks on. Says the card underfoot; the cards around it
/// are its details. Only what is face up is named: the rest is as unknown as it is to a sighted player.</summary>
internal sealed class FieldReader : IScreenReader
{
    public string Id => "field";
    private static FieldScene3D? Scene => GameScenes.Active?.TryCast<FieldScene3D>();
    // a step passes through these states and comes back; the enum's numbers and members differ per game, so go by name
    private static readonly HashSet<string> Walking = new() { "MoveSelectInit", "MoveSelectLoop", "MoveLoop", "MoveEndEvent", "PawnChangeCheck", "NoticeCheck", "AutoSave" };
    public bool IsActive(string scene) => scene == nameof(FieldScene3D) && Scene is { } s && Walking.Contains(s.state.ToString());

    /// <summary>Null while the piece is moving: the card it stands on is read once it can move again.</summary>
    public string? FocusKey()
    {
        var s = Scene; if (s?.state != FieldScene3D.State.MoveSelectLoop || s.playerInfo == null || s.mapInfo == null) { _ready = 0; return null; }
        return ++_ready < 5 ? null : $"{s.mapID}:{s.playerInfo.CurrentMapCardID}"; // the map is ready for an instant between two events
    }
    private int _ready;

    public FocusReadout? ReadFocus()
    {
        var s = Scene!; var here = s.mapInfo.GetCardInfoByMapCardID(s.playerInfo.CurrentMapCardID);
        if (here == null) return null;
        MapCursor.Stopped = true; _read = here.MapCardID; var r = new FocusReadout(Name(here)); var around = s.AdjacentCardInfoList;
        if (MapEvents.Counter() is { Length: > 0 } left) r.Add(left);
        if (around == null) return r;
        for (var i = 0; i < around.Count; i++)
            if (around[i] is { } c && c.MapCardID != here.MapCardID)
                r.Add(ModEntry.Text.Get(c.NotPass && !c.IsBack() ? "field.way_blocked" : "field.way", "direction", Direction(here, c), "card", Name(c)));
        if (MapCursor.WatchedPlaces(s, here) is { Length: > 0 } red) r.Add(red);
        return r;
    }

    /// <summary>An event can take over the moment a card turns over under the piece, and its first line would come instead of what the card shows: a slate
    /// with a pattern to remember, say. Such a card is named at once.</summary>
    public static void TellUnderfoot(FieldScene3D s)
    {
        if (s.playerInfo == null || s.mapInfo == null) return;
        var at = s.playerInfo.CurrentMapCardID; if (at != _under) { _under = at; _dark = s.mapInfo.GetCardInfoByMapCardID(at)?.IsBack() == true; }
        if (!_dark || Walking.Contains(s.state.ToString()) || at == _read) return;
        if (s.mapInfo.GetCardInfoByMapCardID(at) is not { } c || c.IsBack()) return;
        _dark = false; if (Terrain.IsThing(CardMstList.Instance()?.Get(c.FrontImageMstID != 0 ? c.FrontImageMstID : c.CardMstID)?.TryCast<CardMst>())) { ModEntry.Speech.SayEvent(Name(c)); _toldCard = at; _toldCount = ModEntry.Speech.Count; }
    }
    private static int _under = -1, _read = -1, _toldCard = -1, _toldCount; private static bool _dark;
    /// <summary>The card underfoot was the last thing said: once is enough.</summary>
    public static bool JustTold => _read == _toldCard && _toldCount == ModEntry.Speech.Count;

    /// <summary>The game shows a mark on a card that cannot be entered.</summary>
    public static void Install(HarmonyLib.Harmony h) => Hooks.Patcher.Try(h, typeof(FieldScene3D), nameof(FieldScene3D.NotMoveProcessing), postfix: AfterBlocked);
    private static void AfterBlocked(MapCardInfo __0) => Hooks.Patcher.Guard("blocked", () =>
    { if (__0 != null && __0.NotPass) ModEntry.Speech.Say(ModEntry.Text.Get("field.blocked", "card", Name(__0))); });

    /// <summary>The bright border of the card where the story goes on; in one place of Maiden also a red or a blue one.</summary>
    internal static bool Glows(MapCardInfo c) => Glow(c) is { Length: > 0 } g && g != Evil;
    /// <summary>The red border of the cards a guard sees: whoever steps there is caught.</summary>
    internal static bool Watched(MapCardInfo c) => Glow(c) == Evil;
    private const string Evil = "card_glow_evil";
    // "card_glow<back>" is the same border on a face-down card
    private static string Glow(MapCardInfo c) => c.ChangeMaterialName is { Length: > 0 } m && m.Split('<')[0] is "card_glow" or "card_glow_red" or "card_glow_blue" or Evil ? c.ChangeMaterialName.Split('<')[0] : "";
    /// <summary>On the sea floor of Maiden the cards lie face up, but black, until the piece comes to them.</summary>
    private static bool InTheDark(MapCardInfo c) => c.ChangeMaterialName?.StartsWith("card_deepsea") == true;
    internal static string Name(MapCardInfo c)
    {
        var key = Glow(c) switch { "card_glow" => "field.glowing", "card_glow_blue" => "field.glowing_blue", "" => null, _ => "field.glowing_red" };
        var name = PlainName(c); if (CardEffects.On(c) is { Length: > 0 } effect) name += ", " + effect;
        return key == null ? name : ModEntry.Text.Get(key, "card", name);
    }

    private static string PlainName(MapCardInfo c)
    {
        if (c.IsBack()) return ModEntry.Text.Get(MapCursor.Moves(c) ? "field.unknown_moving" : "field.unknown");
        if (InTheDark(c)) return ModEntry.Text.Get("field.dark");
        var id = c.FrontImageMstID != 0 ? c.FrontImageMstID : c.CardMstID; // an event can put another picture on a card
        var mst = CardMstList.Instance()?.Get(id)?.TryCast<CardMst>();
        var name = CardText.Title(c.GetGameObject());
        if (name.Length == 0 && mst != null) name = TextCleaner.Clean(TextManager.Instance().CategoryGet(TextManager.Category.CardName, mst.CardNameTextID, null) ?? "");
        if (name.Length == 0) name = Terrain.Name(mst) ?? Unnamed(c, mst);
        if (Terrain.IsEmptied(mst)) return ModEntry.Text.Get("field.emptied", "card", name);
        return Terrain.IsExit(mst) ? ModEntry.Text.Get("field.exit", "card", name) : name;
    }

    private static string Unnamed(MapCardInfo c, CardMst? mst)
    {
        if (Told.Add(c.MapCardID)) Log.Warn($"Nameless card {c.MapCardID}: card {c.CardMstID}, front {c.FrontImageMstID}, data {(mst == null ? "none" : $"{mst.CardMstID} text {mst.CardNameTextID} picture '{mst.TextureTable}' effect '{mst.TextureEffect}'")}, object {c.GetGameObject()?.name}");
        return ModEntry.Text.Get("field.unnamed");
    }
    private static readonly System.Collections.Generic.HashSet<int> Told = new();

    /// <summary>A card worth going to: it glows, leads out of the map, shows somebody or a thing like stairs, or carries a name of its own, not just ground.</summary>
    internal static bool IsPlace(MapCardInfo c)
    {
        var mst = CardMstList.Instance()?.Get(c.FrontImageMstID != 0 ? c.FrontImageMstID : c.CardMstID)?.TryCast<CardMst>();
        if (CardEffects.On(c).Length > 0) return true; if (InTheDark(c)) return false;
        if (Terrain.IsEmptied(mst)) return Glows(c);
        return Glows(c) || Terrain.IsExit(mst) || Terrain.IsPerson(mst) || Terrain.IsMonster(mst) || Terrain.IsThing(mst) || (mst != null && TextCleaner.Clean(TextManager.Instance().CategoryGet(TextManager.Category.CardName, mst.CardNameTextID, null) ?? "").Length > 0);
    }

    internal static string Direction(MapCardInfo from, MapCardInfo to) => ModEntry.Text.Get("dir." + Way(from, to));
    internal static string Way(MapCardInfo from, MapCardInfo to)
    {
        float x = to.MapX - from.MapX, y = to.MapY - from.MapY;
        return Mathf.Abs(x) >= Mathf.Abs(y) ? (x > 0 ? "right" : "left") : (y > 0 ? "down" : "up");
    }
}
