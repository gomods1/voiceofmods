using System.Collections.Generic;
using System.Linq;
using Il2CppCardAnalogica;
using Il2CppUIFramework;
using UnityEngine;
using VoiceOfCards.Core.Buffers;
namespace VoiceOfCards.Game.Screens;

/// <summary>Question cards with answers below them: title screen, defaults, language, components, deleting data. Each text is told
/// once, also when the same card changes to a second question; after that only the answer that is lit.</summary>
internal sealed class DialogReader : IScreenReader
{
    public string Id => "dialog";
    private OptionItemBaseHandler? _dialog; private readonly HashSet<string> _told = new(); private int _looked = -100;

    public bool IsActive(string scene)
    {
        var now = MenuReader.Listener?.TryCast<OptionItemBaseHandler>();
        if (now == null && (MenuReader.IsOpen || scene == nameof(TitleDialogScene)))
        {
            if (Time.frameCount - _looked >= 10) { _looked = Time.frameCount; _found = Object.FindObjectsOfType<ConfirmationDlg>().FirstOrDefault(d => d.isActiveAndEnabled); }
            if (_found != null && _found.questionCard != null) now = _found;
        }
        if (now == null || _dialog == null || now.Pointer != _dialog.Pointer) _told.Clear();
        _dialog = now; return now != null;
    }
    private ConfirmationDlg? _found;

    /// <summary>Every class of question keeps its cards in fields of its own.</summary>
    private static (InformationCard? Question, InformationCard? Notice) Cards(OptionItemBaseHandler d) =>
        d.TryCast<ConfirmationDlg>() is { } c ? (c.questionCard, c.confirmationCard) : d.TryCast<DeleteDataConfimationDlg>() is { } x ? (x.questionCard, null)
        : d.TryCast<LanguageItemHandler>() is { } l ? (l.questionCard, l.noticeCard) : d.TryCast<SoundItemHandler>() is { } s ? (s.questionCard, s.noticeCard)
        : d.TryCast<ComponentItemHandler>() is { } p ? (p.questionCard, p.noticeCard) : (null, null);

    private static List<string> Text(InformationCard? card) => card == null ? new() : CardText.Read(card.gameObject);
    private List<string> Shown { get { var (q, n) = Cards(_dialog!); return Text(q).Concat(Text(n)).Distinct().ToList(); } }

    private MenuCardButton? Chosen
    {
        get
        {
            var b = _dialog!.buttonList?.Current()?.TryCast<MenuCardButton>(); if (b != null && b.IsHighlighted) return b;
            return _dialog.TryCast<ConfirmationDlg>() is { } c ? new[] { c.confirmButton, c.cancelButton }.FirstOrDefault(x => x != null && x.IsHighlighted) : null;
        }
    }

    /// <summary>A card that only informs has no lit answer: it is still read.</summary>
    public string? FocusKey() { var s = Shown; return s.Count == 0 ? null : $"{_dialog!.GetInstanceID()}:{Chosen?.GetInstanceID()}:{string.Join("|", s)}"; }

    public FocusReadout? ReadFocus()
    {
        var shown = Shown; var said = CardText.Sentences(shown.Where(l => _told.Add(l)).ToList());
        if (Chosen is { } b) said = (said + " " + CardText.Title(b.GetCard()?.GetCardContainer())).Trim();
        if (said.Length == 0) return null;
        var r = new FocusReadout(said); shown.ForEach(l => r.Add(l)); return r;
    }
}
