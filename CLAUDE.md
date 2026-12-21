# Voice of Cards accessibility mods

Screen reader mods for The Isle Dragon Roars (isle), The Forsaken Maiden (maiden) and The Beasts of Burden (beasts).
Playbook: the game-mod-* skills; genre: game-mod-rpg; tier: [managed] through MelonLoader (the games are Unity 2019.4 IL2CPP).
Read STATUS.md first.
Repository: github.com/gomods1/voiceofmods, PUBLIC: nothing from `re/`, no saves, no personal data (names of people, machines, addresses).
Commit after every verified step. The author address of this repository is the no-reply one (set in its own git config).

## Layout
- `src/Core`: no game, Unity or loader reference. Speech (Prism), review buffers, text cleanup, strings. Tested by `tests/Core.Tests`.
- `src/Game`: shared game layer, compiled once PER GAME (`src/Games/Game.props`) against that game's own assemblies.
- `src/Games/<Game>`: `GameProfile.cs` and whatever is true of that game only.
- `tools/scenes.py`: what the scenes show, counted from every event (needs `re/<game>/events.tsv`: test command `events <folder>` at the title);
  `tools/extract_maps.py`, `extract_land.py`, `extract_monsters.py`: game data and pictures to look at, into `re/`.
- Languages: `src/Game/lang/<code>.json` and `src/Game/movies/<code>.txt` (codes of the game: en es fr de it jp). English is the source; new texts go into
  all six. `tools/check_lang.py` checks them (exit 1 on errors), `tools/make_movies.py` writes `en.txt` from NARRATION.md,
  `tools/extract_texts.py` lists the games' own texts in six languages (`re/<game>/words.tsv`), `tools/printed_text.py` cuts text cards out of videos.
- `tools/show.py`, `tools/compare_games.py`: read and compare the dumps in `re/` (never shipped or committed).
- `tools/build.sh [Debug|Release] [game...]` builds in parallel and deploys. Debug carries the test harness (`src/Game/Dev`), Release must not.
- `tools/playtest`: `cli.py` (start, stop, live session), `walk.py` (opening, arrows, map cursor), `journey.py` (automatic player;
  `until=Armería` stops where that place is in reach),
  `probe.py` (same steps in every running game), `options.py` (every option, looks only), `movies.py` (videos, each line against its
  time), `menu.py` (skills, saving), `items.py` (items, equipment, party, collection), `crawl.py` (opens every menu card, looks only),
  `shop.py game place [sell] [buy]` (a shop), `smoke.py`. All three games run at the same time.
  `again.py [game...] [slot=1] [nobuild] [save]` is the loop after a change: close, build, start, load.
  `cards.py game [seconds] [play|rules] [rule=...]` plays the card game by ear; call it again to go on.
  `steps.py game press:A wait:2 get:Path shot:name ...` is a few steps by hand, with everything that was heard.
  `album.py game [first section] [how many]` leafs through the collection with everything unlocked, `party.py` swaps with the reserve, `skills.py` the monster skills.
  Harness: `album`, `allrules` (card game), `join 1010 1020 ...` (heroes), `submit [name]` (text box); none of them writes to the save, but never save after them.
  `scene.py game map card event page` goes to any event of the story and hears it out (commands `goto`, `force`). Never save after it.
  `visit.py game map card "Right Up"` walks on any map laid out as at first; `layout.py game map` draws it from the game's data. `slates.py` solves the slates of Beasts by ear. Harness: `cards [all]`, `layouts <folder>`, `weather <type>`, `ending credits|gameover`.
  `flee.py game [map card]` meets a random fight (harness command `encounter`), looks at the details and flees: isle 1 9, maiden 14 111, beasts 26 159.
  `fight.py game group map card [seconds] [open] [details]` fights a certain group (`fights <file>` lists them all into re/<game>/fights.tsv, * = boss; `fight <group>`).
  `effects.py game` photographs the effects on a portrait of the open scene.
  Harness commands: `help open|next|close`, `pad <Key>` (stand-in gamepad), `guide` (key pictures), `review`, `cursor`, `get <Path>[index]`. Lines the
  game's voice says are heard as "(voice) ...". The tools make the mod speak English (`words en`), whatever the game's language; set the variable
  `VOC_WORDS=game` to hear it as the player does.
  `journey.py ... speed=4 cheat` only to get somewhere: faster clock, fights that cannot be lost.
- Unit tests: `dotnet run --project tests/Core.Tests` (a plain program: `dotnet test` runs nothing and still exits 0).
- `tools/steam.txt`: this machine's Steam library, read by the build and every tool. Never write the path anywhere else.

## Machine
A powerful desktop since 2026-12-20, not the laptop the project began on. No performance restrictions: run the three games at once,
with no frame cap and no reduced drawing, and build while they run.

## Facts about the games (read from the dumps or seen running)
- Same codebase: 2808 types in all three, 2423 with identical members. Enum VALUES differ (BattleScene.SceneState.EndBattle is
  35, 38, 41), so one DLL for all three would misread state. Hence one build per game. Isle lacks a few classes (monster skills): `#if !ISLE`.
- Scene: `BaseSceneManager.Instance().GetActive()`, identified by class name. `GetName()` is empty; `GameInstance.activeScene` is null.
- Keyboard enters in `ControlStatus.ImportKeyboard`, which turns keys into pad buttons. Exception: PlayMaker screens (fight result)
  use `CAInputActions`, with bindings of their own, where any arrow or Enter moves on. Hide claimed keys in both.
- Keys the games use: Enter, Space, Backspace, Escape (menu), WASD, arrows (camera), Z X Q E C V R F N M L K, comma, F1. Free: Tab, Home, F2.
- Buttons on the map: A confirm, B back, X next objective, Plus main menu (only once the story has unlocked it).
- State enums: compare by NAME (`.ToString()`), because their numbers differ per game.
- Standing on a shop's card, the map cursor does not list that shop: step away first.
- Map cards are 112 x 160 units; the map's `MapX`/`MapY` are in those units, not in cards.
- Stairs, pits, levers and the like have no name in the game's data: `terrain.txt` marks them with "!" so that Tab offers them.
- Some choices ("Squeeze") are confirmed by HOLDING Enter; a short hold only lifts the card.
- Text: `TextManager.Get`. Languages: Japanese, English, French, German, Italian, Spanish.
- Title entries by `buttonSelectIndex`: 0 continue, 1 new game, 2 options. The last one of Maiden opens the shop page: never confirm it.
- Title order: the scene appears before the menu takes input; `TitleView.isInput` says when it does.
- Started directly, the games relaunch through Steam. `steam_appid.txt` beside the exe stops that. Development only: remove before release.

- Card game (`src/Game/CardTable`): scene `MultiplayScene` derives from `BattleScene`; state in `CMG_GameInfo.Instance()`, phases in
  `processManager`. The scene knows its manager only when opened from a town, so `TableReader.Manager` searches for it.
- The table and nothing else reads its keys from InControl bindings (`KeyBindingSource`), not from `ControlStatus`.
- `AlimNetwork.OfflineMode` is false in the online game room: there the mod stays silent and claims no keys.
- The title's "Sala de juegos" entry is grey until a match was offered in a town; it then sits at index 3. The test command `opentable` opens it anyway.
- Something newly unlocked shows one `NoticeScene` page at the next start, to be confirmed once.
- A card's effect works only in the kind of set its `MultiSkillTerm` names (equal cards or a run).

- Maps where sight decides: Maiden 30 and 32 (guards; `card_glow_evil` is the red border of the cards they see), 34 (nest: counter, monsters that walk),
  Beasts 37 (snowballs, hidden cards until they fall) and 26 (slates with patterns). `MapEvents` and `MapCursor.LookAround` tell them.
  Maiden 60 (sea floor: bubbles over the four places to find, `CardEffects`; black cards have the material `card_deepsea`).
- `PlayerLog.isAllowJumpMoving` is switched off by the story on such maps: only neighbours are in `MovePossibleCardInfoList` then, and Enter on a
  place tells the way instead. `GetAdjacentCardInfoList` is empty for a wall, also for one that lies face down: never let that show.
- An event can start the moment a card turns over under the piece: `FieldReader.TellUnderfoot` names it before the event's first line.
- `EffectManager.effectComponent.effectList` holds what is playing; a map effect hangs on the card's transform.
- A map change files the cards of the map that is left under `FieldScene3D.mapID`, and that number changes before `mapInfo` does: recognise a map by the
  pointer of its `mapInfo`.

- The game says its language is `jp` for the first moments after the start, until its settings are read: never act on it before the title.
- Fights: the game master's card is `BattleScene.gmEventMst` while `gmEventState` is not Null; it may lie there before the first turn and waits for confirm.
  Giants are built from cards that are units with `IsOrnament`: never count them. Dice of fights and story all go through `DiceManager.DiceDrop`.
- `GameSoundManager.VoicePlay` starts the narrator's voice just before the card with the line is laid.

## Pitfalls
- `CardObject3D.IsBack()` lies for story cards; go by where the card points (`Pictures.FaceDown`).
- An answer can be a picture without any text: every list needs a fallback that says something.
- A slot, list or card that the game fills in later must not be read before: after saving, the mod said "empty". Find the game's own busy flag.
- A story card holds the text of both its sides, the locked one too. Read only the side that shows. That is where `StoryCard.card` points; the stack's
  `IsBaseCardFront` is about the picture beside it.
- Skill and party screens have a second cursor while something is picked up for a swap; the game keeps lighting the first one (`MenuReader.SecondCursor`).
- Labels for numbers beside icons are proved against a value the game computes, not by the order of the fields.
- Never call `AccessTools.TypeByName` with a name that may miss: it froze the game for seconds. Use `TypeLookup`.
- A test must wait for the game's own ready flag, not for the scene name.
- The map cursor takes the game's keys while it is open (only E, the objective, gets through). A test that leaves it open hears silence.
- Compare every list with the picture: labels on a card ("equipped") and darkened cards ("cannot wear it") are easy to miss in the fields.
- A key released while another window is in front stays "held" in Unity, and `Input.anyKey` stays true. Never wait for it alone.
- A test that presses confirm blindly changes the player's settings: lists differ in length per game, and in Beasts they wrap round. Check
  what was heard before every confirm, and put back what was changed.
- An object the mod adds to a game screen may be moved by the game's own animation, or not at all: arrange it after the animation ended.
- `NextQuestCard.nextQuest` and similar component fields can be empty while the card shows text: read the card object.
