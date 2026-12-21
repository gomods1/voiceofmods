# Voice of Cards Accessibility

Mods that let a blind player play the three Voice of Cards games on PC with a screen reader and the keyboard or a gamepad:

- Voice of Cards: The Isle Dragon Roars
- Voice of Cards: The Forsaken Maiden
- Voice of Cards: The Beasts of Burden

*[En español](README.es.md)*

State: test version. All screens met so far are read in all three games, but none of the games has been played to its end with the mod yet.
What is known to be missing is at the end of this page.

## What the mod does

- Reads the story, questions, menus, options, shops, equipment, collection and results, in the language the game is set to:
  English, Spanish, French, German, Italian or Japanese.
- Describes the pictures: people, monsters, things on cards, what the cards do during a scene, and the videos between chapters.
- Walks the map with the arrow keys, card by card, and offers a map cursor that lists the places you know and walks there.
- Tells what the map shows without words: weather, cards that move, red borders where guards look, bubbles or a glow on a card. Where the
  story only allows single steps, it tells you the way instead of walking it.
- Says everything that happens in battle, and keeps lists of both sides that you can read at any time.
- Reads the card game that is played in the towns. In its online room the mod stays silent and takes no keys.

The mod changes nothing about how the game plays. Your saves stay the game's own and load without the mod.

## Installing

You need the Steam version of the game, Windows 64 bit, and a screen reader (NVDA, JAWS and others; without one, Windows' own voice).

1. Download the zip file of your game from the [releases](https://github.com/gomods1/voiceofmods/releases).
2. In Steam, open the game's context menu, choose Manage, then Browse local files. The game's folder opens.
3. Extract the whole zip into that folder. `version.dll` must end up beside the game's program.
4. Start the game from Steam. The first start needs an internet connection and takes a minute or two, because the loader prepares
   itself. Nothing is said during that time. Later starts are quick.
5. You hear "Voice of Cards Accessibility loaded". Press F1 whenever you want to know the keys.

To remove the mod, delete `version.dll` and the folders `MelonLoader`, `Mods`, `Plugins`, `UserLibs` and `UserData` from the game's folder.

## Keys

The game's own keys keep working. F1 always lists the keys of the screen you are on, the game's and the mod's.

| Key | What it does |
|---|---|
| Arrows, Enter, Backspace | Choose, confirm, go back. On the map the arrows walk one card |
| Control+Up, Control+Down | Read more about the selected thing, one line at a time |
| Control+Left, Control+Right | Change what is being read: selected thing, story, events, party, battlefield |
| Tab, Shift+Tab (map) | Go through the places you know, nearest first. Enter walks there, Home goes back to where you are, Escape closes |
| E (map) | Where to go now |
| Escape (map) | The game's main menu |
| F1 | Help |
| F2 | Say the last line again |

Gamepad: the right stick does what Control and the arrows do, pressing it repeats the last line. The left trigger opens the help. The shoulder
buttons go through the places on the map, the confirm button walks there.

## Settings

The game's options have one more section, "Accessibility": descriptions of pictures, movements and videos, new places in sight, key hints, and
whether lines the game master says aloud in your language are read as well.

## Known gaps

- Not met in a real game yet, so not checked: the endings, most bosses, running away from a battle, some rare questions.
- The translations were not read by native speakers yet.
- Real gamepads were not tried, only a simulated one.

Please report problems as an [issue](https://github.com/gomods1/voiceofmods/issues), with the file `MelonLoader/Latest.log` from the game's folder.

## For developers

`CLAUDE.md` holds the layout and what was learnt about the games, `ROADMAP.md` the plan, `STATUS.md` what was checked. `tools/build.sh Debug` builds
all three; the path to the Steam library goes into `tools/steam.txt`.

Not affiliated with Square Enix. The mod contains no game files. Libraries used: see [THIRD_PARTY.md](THIRD_PARTY.md).
