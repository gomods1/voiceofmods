# Hook targets

"Seen working" names the games where the effect was observed in the running game (isle 1.0.3, maiden 1.0.3, beasts 1.0.0).

| Target | Use | Seen working |
|---|---|---|
| `ControlStatus.ImportKeyboard` postfix | hide keys the mod claims; arrows walk; gamepad buttons the mod uses; test input | isle, maiden, beasts |
| `GameSoundManager.VoicePlay(int, ushort, float)` postfix | whether the narrator says the line that comes next | isle, maiden, beasts |
| `CAInputActions.SendActionEvent` prefix, `CAInputAction.OnUpdate` prefix | hide claimed keys from the PlayMaker screens, which have key bindings of their own | installed in all three; test key seen in beasts; Ctrl held there not tested |
| `EventCmdChoices.DoCommand` postfix | which choice is open | isle, maiden, beasts |
| `TelopViewManager.TextViewDraw` postfix | subtitles of the game master | isle, maiden, beasts |
| `EventCmdMapCameraMove.DoCommand` prefix (called every frame until done) | the view goes to a card | isle, maiden, beasts |
| `EventCmdDisplayCarryingGold.DoCommand`, `EventCmdChangePossessionGold.DoCommand` postfix | gold in the corner (`UIMoneyAnim.moneyCardObject`) | isle (seen) |
| `EventCmdMapEffect.DoCommand` prefix | weather and light over the map (types 0 to 19, table in `MapEvents`) | maiden, beasts |
| `EventCmdPrefabCreate.Initialize` postfix | title of the story, a picture per language | isle |
| `UIMapNameDisplayAnim.Initialize` postfix | name of the place on arrival (`CardMstID`) | isle, maiden, beasts |
| `FieldScene3D.NotMoveProcessing` postfix | "Blocked: ..." | isle, beasts |
| `MenuCardButton.Highlight`, `TopMenuCard.Highlight` postfix | focus in the main menu and the options sections | isle, maiden, beasts |
| `KeyBindingSource.GetState`, `GetValue` postfix | card table: hide claimed keys, arrows act as WASD, test input | isle, maiden, beasts |
| `DiceManager.DiceDrop` postfix (third argument: the number) | dice of fights, fleeing and the story; `IsRotationAnim` while they spin, `IsDiceAnim` until they lie | isle, maiden, beasts |
| `CMG_GameView.RollDiceAnime` postfix | card table: the number of the dice, and a turn lost to it | isle, maiden, beasts |
| `CMG_ProcessOtherInfoViewCtrl.SlidePlayerBoard` postfix | card table: N and M, one player after the other | not yet |
| `BattleUnit.DecCurrentHp` prefix | how a hit landed | beasts |
| `StatusMenuCard.SetCharacterInformation` postfix | whose level-up card it is | not yet |

Test builds only: `EventRandom.LotteryEventData` prefix (`encounter`), `EventCmdBattle.DoCommand` prefix (`fight`), `PlayerCardCollection.GetCollectionCardState`,
`IsUnlocked`, `IsBackUnlocked` postfix (`album`), `MultiSystemInfo.IsCardMultiFlag` postfix plus the switches 4111 to 4114 (`allrules`).

Fights, read without a hook: `gmEventMst` with `gmEventState` (event card), `escapeStateState`, `escapeSelectIndex`, `escapeChoiceCardList`, `escapeDescCard1` to `3`
(fleeing), `playStateCase`, `detailsIndex`, `detailsObjectList`, `detailsGmCard` (details). Menu: `FormationSkillDetailView` / `FormationCollectSkillDetailView`
(`IsChangeView` = the lower tray, `selectedSetSkillCardIndex` = picked up), `FormationPartyMenu.currentState` (`SELECTED_SUB_CHARA` = picked in the reserve).

Read without a hook: `BattleScene` (`sceneState`, `battleSelectState`, `choiceObjectList[selectIndex]`), story cards (event engine's
graphic layers), `MainMenu.Instance.inputHandler` (the part of the menu that takes the keys: `OptionItemMenuBase` for the values of a
setting, `OptionItemBaseHandler` for a question, `SubMenu` for a section), `OptionItemMenuBase.flipCardList` (the value in use; not for the
languages: after "No" it keeps the refused one, so `GetTextLanguageIndex` / `GetVoiceLanguageIndex` are asked), `ComponentItemMenu.
CheckComponentOpenSwitch` (unlocked) and `ComponentItemContainer.GetMst(i).DLCSetID` (extra content), `SaveView.buttonList`,
`YesNoView.buttons`, `MovieManager...criVideo.player.frameInfo` (time / tunit = seconds), `InputTextManager`, `NextQuestCard` (objective), `MapCardInfo.ChangeMaterialName == CardGlowKey` (glowing card).

## Shops, skills, saving (read without a hook)
- `ShopView`s stay in the scene's `viewList` after closing: take the newest whose menu `status` is not "Exit". State = that `status`, by name.
- Goods: `buySlide` and `partySlide` (`GetNowSelectCard`, `selectPage`, `OnePageObjMaxCnt`); questions and notices ("too little gold"): `choicesList`.
- Equipment numbers on any card: `CardApp1` life, `CardApp2` attack, `CardApp3` defence, `CardApp4` speed. Proved by nine articles in Maiden against
  the change the shop shows for the character. The order on the card is another one: attack, defence, speed, life.
- What a piece changes for each character: `ShopCharacterCard.memoCtrl` (`equipMemo` with before/after numbers, or `planeMemo` with a word).
- Who can wear it: `ShopCharacterCard.equipDispState` by name (Not, Can, Equipped); the words come from `planeMemo.equippedTextKey` and
  `notEquipableTextKey`. The game only darkens the card of somebody who cannot, and shows that person's numbers all the same.
- After a sale of the last of its kind nothing is lit until an arrow is pressed, and the old message stays in `messageList`.
- The gold counts down while the card "you have bought" already lies there, so the purse is read again (`FollowPurse`).
- Skills: `FormationSkillDetailView.skillCards` holds used and spare skills together; `skillButtonList` the tray being chosen from.
- Saving: `SaveView.isSaving` is true until the slot has its new text, about 2 s. `YesNoView.selected` is the SLOT, not the answer; the answer is
  `buttons.CurrentIndex`.

## Items, equipment, party, collection (read without a hook)
- `MainMenu.Instance.inputHandler` is the part that takes the keys: `ItemEventHandler` (use, examine, throw away), `ItemEventConsume` (on whom),
  `ItemEventConsumeRangeAll` (not in Isle), `ItemEventDiscard`, `CardViewHandler` / `CardViewer` (the card held up), `FormationEquipMenu`,
  `FormationPartyMenu`, `Collection` (`cardCollectedLabel`, `pageLabel`), `CollectionEventHandler` (`cardStoryStack.IsBaseCardFront`).
- Monster skills (Maiden, Beasts): `FormationCollectSkillMenu`, and `FormationCollectSkillCheckView` for the question. The question was never met.
- A character the item is no use to has the card's mask switched on; confirming there does nothing in the game.
- Life after healing: `MenuCard3DStatus.CharacterInfo.GetStatusInfo().BaseNowHp`, compared while the screen is open.
- Cards that are only a picture (collection): name through `CardMstList.Get(CardMstId)`, then the portrait's words.
- Party screen: once somebody is picked up (`selectedMainCharaCardIndex` >= 0) a second cursor moves; it is the lit card of `buttonList` or
  `changePartyList` that is not the picked one. `Highlight` is called for the picked one after every step, so the hook alone names the wrong person.

## Story scenes
- `EventCmd3DImage.DoCommand` (postfix): lays a card; `CardId` is the picture, `graphicLayer` the layer it lies on. The card object itself does not
  know: `CardObject3D.cardID` stays 0 in Maiden and Beasts and does not exist in Isle. Runs every frame until the card lies there.
- Face down: where the card points (`forward` against the camera's). `CardObject3D.IsBack()` is true for story cards that were never turned.
- `EventCmd3DImageAnim.DoCommand` (prefix, `Status` Start): `id` is the number in the layer's name `EventCmdImageKey<n>`; `animName` the movement.
  The group command creates single ones; whether those pass through the same method was not seen yet.
- `EventCmdEffectPlay.DoCommand` (prefix, `CmdState` Init): `CardType` 1 = card of the scene, 0 = card of the map; the file name is in `EffectMstList`.
- `EventCmdCameraShake.DoCommand` (prefix, `State` Init).
- `BattleUnit.GetCardMst()`: the fighter's card, for the picture.

## The mod's section in the options (`OptionsTab`)
- `OptionMenuView.OnEnable` (prefix): the top cards are in `InTitleTopButtonList` (5) and `InGameTopButtonList` (3). A section is copied from the
  card's `menuPrefab` when it is chosen, and the copy is named after `menuName`: that name tells the mod's own copies from the game's.
- `OptionMenuView.OnOpenComplete` (postfix): the opening animation puts the game's own five cards back where they were built, so the row is arranged after it.
- `ShadowMenu` (`CreateCard`, `PreprocessMenuLoad`, `OnMenuLoad`, `OptionApplicationProcess`) is the pattern for every value list of the mod.
- `OptionSubMenuSoundSetting.ResetDefaults` and `ConfirmationDlg.Initialize`: "reset to default" inside the mod's section.
- Checked for all three games: each of these methods has code of its own (an address shared with other methods would hook those too).
- On-screen key hints (no hook): children of `UICanvas` with `Base/AffiliatedImage`; the sprite's name ends in `symbol-<device>-<nn>`.
