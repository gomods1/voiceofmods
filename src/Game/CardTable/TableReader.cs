using System;
using Il2CppCardAnalogica;
using VoiceOfCards.Core.Buffers;
using VoiceOfCards.Game.Screens;
namespace VoiceOfCards.Game.CardTable;

/// <summary>The card game of the game room, while something can be chosen: a card of the hand or of the common area, a player, a
/// set, yes or no, the menu. The game gives all of them the same choice controller; the focus is what its index points at.</summary>
internal sealed class TableReader : IScreenReader
{
    public string Id => "table";
    /// <summary>The scene knows its manager only when the table was opened from a town, not from the title menu: so it is searched for.</summary>
    internal static CMG_GameManager? Manager
    {
        get
        {
            if (!AtTable) return _manager = null; if (_manager != null) return _manager;
            if (UnityEngine.Time.frameCount - _looked < 15) return null; _looked = UnityEngine.Time.frameCount;
            return _manager = UnityEngine.Object.FindObjectOfType<CMG_GameManager>();
        }
    }
    private static CMG_GameManager? _manager; private static int _looked = -100;
    internal static CMG_GameView? View => Manager is { } m && m.MultiView is { } v && v != null ? v : null;
    /// <summary>Set once a frame, for the key hook, which runs for every binding.</summary>
    internal static bool AtTable, Online;
    public bool IsActive(string scene) => AtTable;

    /// <summary>What lies on top comes first: a question covers the cards.</summary>
    private static CMG_CardObjChoicesBase? Open()
    {
        var v = View; if (v == null) return null;
        foreach (var c in new CMG_CardObjChoicesBase?[] { v.GiveUpConfirmObj, v.MenuChoicesObj, v.ConfirmChoicesObj, v.PlayerChoiceObj, v.SharedCardObj })
            if (c != null && c.choiceCtrl is { } k && k != null && k.NowOperate && k.IsInputActive && !k.IsPause) return c;
        return null;
    }

#if DEV
    /// <summary>For the tests: what kind of thing is being asked for.</summary>
    internal static string Zone { get { var z = Mine ? Open() : null; var v = View; return z == null || v == null ? "none" : z.Pointer == v.PlayerChoiceObj.Pointer ? "hand" : z.Pointer == v.SharedCardObj.Pointer ? "common" : z.Pointer == v.MenuChoicesObj.Pointer ? "menu" : "question"; } }
#endif
    private IntPtr _zone, _seen; private int _turn = -1, _back; private float _since;
    /// <summary>Counts how often the view of the whole table was closed: the selected card is then said again, with its place.</summary>
    internal static int Returned;

    /// <summary>The rivals choose with the same controllers; only the player's own turn to choose is a focus.</summary>
    private static bool Mine => Manager?.processManager?.GetInputPlayerInfo() is not { } p || (p.IsPlayer && !p.IsAI);

    private static (CMG_CardObjChoicesBase Zone, CMG_CardObjectBase? Card, int Index, int Count)? Chosen()
    {
        var z = Open(); if (z == null || !Mine) return null; var i = z.SelectIndex; var l = z.CardObjList;
        return l == null || l.Count == 0 || i >= l.Count ? null : (z, i < 0 ? null : l[i], i, l.Count);
    }
    /// <summary>The card knows it; the controller's list of picked numbers is out of step while a card leaves the row.</summary>
    private static bool Picked(CMG_CardObjectBase c) => c.GetChoiceComponent() is { } k && k != null && k.IsSelected;
    private static bool IsPlain(CMG_CardObjectBase? c) => c != null && c.targetInfo?.TryCast<CMG_PlayingCardInfo>() != null;

    /// <summary>Between the menu and its question the hand is open for a moment: a zone counts once it stays.</summary>
    private bool Settled(IntPtr zone)
    {
        if (zone != _seen) { _seen = zone; _since = UnityEngine.Time.unscaledTime; }
        return UnityEngine.Time.unscaledTime - _since > 0.3f;
    }

    public string? FocusKey() => Chosen() is { } c && Settled(c.Zone.Pointer) ? $"{c.Zone.GetInstanceID()}:{(c.Card == null ? 0 : c.Card.GetInstanceID())}:{c.Index}:{IsPlain(c.Card) && Picked(c.Card!)}:{Returned}" : null;

    public FocusReadout? ReadFocus()
    {
        var (z, card, i, n) = Chosen()!.Value; var t = ModEntry.Text;
        if (card == null) return new FocusReadout(t.Get("choice.open", "count", n)); // a question opens with nothing lit
        var r = TableWords.Describe(card); if (r == null) return null;
        var shared = View!.SharedCardObj is { } s && s != null && s.Pointer == z.Pointer; var area = shared ? TableWatcher.CommonArea : t.Get("table.hand");
        var plain = IsPlain(card); var turn = CMG_GameInfo.Instance().TurnCnt;
        var text = plain && Picked(card) ? t.Get("table.picked", "card", r.Summary) : r.Summary;
        if (plain && (_zone != z.Pointer || _turn != turn || _back != Returned)) text = area + ": " + text;
        _zone = z.Pointer; _turn = turn; _back = Returned;
        var o = new FocusReadout(text); r.Details.ForEach(d => o.Add(d)); if (plain) o.Add(area);
        return o.Add(t.Get("position", "n", i + 1, "total", n));
    }
}
