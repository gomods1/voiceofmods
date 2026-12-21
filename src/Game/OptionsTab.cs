using System;
using Il2CppCardAnalogica;
using Il2CppTMPro;
using UnityEngine;
using VoiceOfCards.Core;
using VoiceOfCards.Core.Config;
using VoiceOfCards.Game.Hooks;
using Object = UnityEngine.Object;
namespace VoiceOfCards.Game;

/// <summary>The mod's own section in the games' options, made of the games' own cards. The games build every section by copying a
/// prefab, so a changed copy of the sound section is put beside the others, and each of its cards opens a copy of the list for
/// shadows. The hooks act on those copies only: their names begin with Mark. Reading them aloud is the work of the ordinary readers.</summary>
internal static class OptionsTab
{
    private const string Mark = "VoiceOfCardsAccessibility.", Section = Mark + "section";
    private static ModSettings Settings => ModEntry.Settings;
    private static bool Ours(string? name) => name != null && name.StartsWith(Mark, StringComparison.Ordinal);
    private static Setting? Of(Component? c) => c != null && Ours(c.gameObject.name) ? Settings.Find(c.gameObject.name[Mark.Length..]) : null;
    private static string Label(string name) => ModEntry.Text.Get(name == Section ? "setting.section" : "setting." + name[Mark.Length..]);
    private static string Word(Setting s, int i) => ModEntry.Text.Get("value." + s.Values[i]);

    public static void Install(HarmonyLib.Harmony h)
    {
        Patcher.Try(h, typeof(OptionMenuView), nameof(OptionMenuView.OnEnable), prefix: BeforeOpen);
        Patcher.Try(h, typeof(OptionMenuView), nameof(OptionMenuView.OnOpenComplete), postfix: AfterOpened);
        Patcher.Try(h, typeof(TopMenuCard), nameof(TopMenuCard.SetCardText), postfix: AfterCardText);
        Patcher.Try(h, typeof(TopMenuCard), nameof(TopMenuCard.UpdateText), postfix: AfterCardText);
        Patcher.Try(h, typeof(ShadowMenu), nameof(ShadowMenu.CreateCard), postfix: AfterCreate);
        Patcher.Try(h, typeof(ShadowMenu), nameof(ShadowMenu.PreprocessMenuLoad), prefix: BeforeMark);
        Patcher.Try(h, typeof(ShadowMenu), nameof(ShadowMenu.OnMenuLoad), postfix: AfterLoad);
        Patcher.Try(h, typeof(ShadowMenu), nameof(ShadowMenu.OptionApplicationProcess), prefix: BeforeApply);
        Patcher.Try(h, typeof(OptionSubMenuSoundSetting), nameof(OptionSubMenuSoundSetting.ResetDefaults), prefix: BeforeReset);
        Patcher.Try(h, typeof(ConfirmationDlg), nameof(ConfirmationDlg.Initialize), prefix: BeforeQuestion);
    }

    private static void BeforeOpen(OptionMenuView __instance) => Patcher.Guard("options tab", () => Build(__instance));

    private static void Build(OptionMenuView view)
    {
        OptionTopMenuCard? sound = null, game = null;
        foreach (var list in new[] { view.InTitleTopButtonList, view.InGameTopButtonList })
            for (var i = 0; list != null && i < list.Count; i++)
            {
                if (list[i] == null) continue; if (Ours(list[i].menuName)) return;
                if (list[i].menuPrefab?.GetComponent<OptionSubMenuSoundSetting>() != null) sound ??= list[i];
                if (list[i].menuPrefab?.GetComponent<OptionSubMenuGameSetting>() != null) game ??= list[i];
            }
        GameObject? values = null; var rows = game?.menuPrefab.GetComponent<SubMenu>().cards;
        for (var i = 0; rows != null && i < rows.Count; i++) if (rows[i]?.menuPrefab?.GetComponent<ShadowMenu>() != null) values = rows[i].menuPrefab;
        if (sound == null || values == null) { Log.Warn("The options look different: no section for the mod's settings"); return; }

        // copies in a switched off object never start by themselves; the game copies them again when the player opens them
        var store = new GameObject(Mark + "store"); store.SetActive(false); store.transform.SetParent(view.transform, false);
        var section = Object.Instantiate(sound.menuPrefab, store.transform); var menu = section.GetComponent<SubMenu>(); var cards = menu.cards;
        menu.conditionCards?.Clear();
        var step = cards.Count > 1 ? (cards[cards.Count - 1].transform.localPosition - cards[0].transform.localPosition) / Math.Max(1, Settings.All.Count - 1) : Vector3.zero; // the same column, more cards
        while (cards.Count < Settings.All.Count)
        {
            var last = cards[cards.Count - 1]; cards.Add(Object.Instantiate(last.gameObject, last.transform.parent).GetComponent<TopMenuCard>());
        }
        for (var i = cards.Count - 1; i >= Settings.All.Count; i--) { Object.DestroyImmediate(cards[i].gameObject); cards.RemoveAt(i); }
        var top = cards[0].transform.localPosition;
        for (var i = 0; i < cards.Count; i++) { cards[i].transform.localPosition = top + step * i; cards[i].menuName = Mark + Settings.All[i].Id; cards[i].menuPrefab = values; }

        var tab = Object.Instantiate(sound.gameObject, sound.transform.parent).GetComponent<OptionTopMenuCard>(); tab.gameObject.name = Section; tab.menuName = Section; tab.menuPrefab = section;
        view.InTitleTopButtonList?.Add(tab); if (view.InGameTopButtonList != null && view.InGameTopButtonList.Pointer != view.InTitleTopButtonList?.Pointer) view.InGameTopButtonList.Add(tab);
        foreach (var places in new[] { view.cardPositionStart, view.cardPositionEnd }) MakeRoom(places, view.InTitleTopButtonList!.Count); // used during play
        _gap = 0;
    }

    /// <summary>The animation that opens the options knows only the game's own cards and puts them back where they were built.</summary>
    private static void AfterOpened(OptionMenuView __instance) => Patcher.Guard("options row", () =>
    {
        var row = __instance.topButtonList; var n = row?.Count ?? 0; if (n < 3 || !Ours(row![n - 1].menuName)) return;
        var first = row[0].transform.localPosition; if (_gap == 0) _gap = n > 5 ? Closer(row[1].transform.localPosition.x - first.x, n) : row[1].transform.localPosition.x - first.x;
        foreach (var t in new[] { row[n - 1].frontText, row[n - 1].backText }) if (t != null && row[0].frontText is { } like) t.fontSizeMax = like.fontSize; // the game sets its size later than its text
        for (var i = 1; i < n; i++) { var p = row[Math.Min(i, n - 2)].transform.localPosition; p.x = first.x + _gap * i; row[i].transform.localPosition = p; }
    });
    private static float _gap;

    /// <summary>The cards of the top row have fixed places. The row at the title was as wide as the screen already, so all move a little closer.</summary>
    private static float Closer(float gap, int cards) => gap * (cards - 2) * 1.04f / (cards - 1);
    private static void MakeRoom(Il2CppSystem.Collections.Generic.List<Vector3>? places, int cards)
    {
        if (places == null || places.Count < 2 || cards < 3) return;
        var first = places[0]; var step = Closer(places[1].x - first.x, cards);
        for (var i = 1; i < Math.Max(cards, places.Count); i++) { var p = places[Math.Min(i, places.Count - 1)]; p.x = first.x + step * i; if (i < places.Count) places[i] = p; else places.Add(p); }
    }

    private static void AfterCardText(TopMenuCard __instance) => Patcher.Guard("options card", () =>
    {
        if (!Ours(__instance.menuName)) return; var text = Label(__instance.menuName);
        foreach (var t in new[] { __instance.frontText, __instance.backText })
        {
            if (t == null) continue;
            if (!t.enableAutoSizing) { t.fontSizeMax = t.fontSize; t.fontSizeMin = t.fontSize / 2; t.enableAutoSizing = true; } // a long word gets smaller letters
            t.enableWordWrapping = false; t.text = text;
        }
    });

    private static void AfterCreate(ShadowMenu __instance) => Patcher.Guard("options values", () =>
    {
        if (Of(__instance) is not { } s || __instance.itemContainer is not { } box) return;
        while (box.optionMenuCards.Count < s.Values.Count) { var more = new OptionMenuCardShadow(false); more.SetParent(box.gameObject); more.SetFront(); box.optionMenuCards.Add(more); }
        for (var i = 0; i < s.Values.Count; i++) box.optionMenuCards[i].SetCardText("Shadow", Word(s, i)); // the name of the object that holds the text
        Write(box.descriptionCard?.GetCardContainer(), ModEntry.Text.Get($"setting.{s.Id}.about"));
    });
    private static void Write(GameObject? card, string text)
    {
        if (card == null) return;
        foreach (var t in card.GetComponentsInChildren<TMP_Text>()) if (!string.IsNullOrWhiteSpace(t.text)) { t.text = text; return; }
        Log.Warn($"No text on the options card for '{text}'");
    }

    private static bool BeforeMark(ShadowMenu __instance)
    {
        if (Of(__instance) is not { } s) return true;
        Patcher.Guard("options value in use", () => __instance.EnableCardChange(__instance.itemContainer.GetCard(s.Index))); return false;
    }
    private static void AfterLoad(ShadowMenu __instance) => Patcher.Guard("options value in use", () =>
    {
        if (Of(__instance) is not { } s) return; // the game has just put the cursor where the setting for shadows is
        var box = __instance.itemContainer; var cards = box.optionMenuCards;
        if (cards.Count > 2) // laid out for two: move all of them to the left, and the explanation back over their middle
        {
            var aside = (cards[2].GetLocalPosition().x - cards[1].GetLocalPosition().x) * (cards.Count - 2) / 2; box.transform.position -= box.transform.TransformVector(new Vector3(aside, 0, 0));
            if (box.descriptionCard is { } about) { var p = about.GetLocalPosition(); p.x += aside; about.SetLocalPosition(p); }
        }
        __instance.AllOptionEffectDisplayOff(); __instance.buttonList.ChangeActiveButton(s.Index); __instance.DisplayActiveOptionEffect();
    });
    private static bool BeforeApply(ShadowMenu __instance)
    {
        if (Of(__instance) is not { } s) return true;
        Patcher.Guard("options value chosen", () => Settings.Set(s, __instance.buttonList.GetCurrentIndex())); return false;
    }

    private static bool BeforeReset(OptionSubMenuSoundSetting __instance)
    {
        if (!Ours(__instance.gameObject.name)) return true;
        Patcher.Guard("options reset", () =>
        {
            Settings.Reset(); var open = __instance.menuContents?.GetComponentInChildren<ShadowMenu>(); if (Of(open) is not null) open!.OnCardSelect(open.buttonList.GetButton(0));
        });
        return false;
    }
    private static void BeforeQuestion(ConfirmationDlg __instance, ref string questionTitle, ref string questionText)
    {
        var menu = __instance.GetComponentInParent<OptionSubMenuSoundSetting>(); if (menu == null || !Ours(menu.gameObject.name)) return;
        questionTitle = ModEntry.Text.Get("setting.section"); questionText = ModEntry.Text.Get("setting.reset");
    }
}
