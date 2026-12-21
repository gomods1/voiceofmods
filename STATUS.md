# Status

Read this first. Last updated 2026-12-21 (fourth session on the desktop). The code is on github.com/gomods1/voiceofmods (public).

## Current state

Debug build of this date is in the three game folders. "Seen" means heard in the running game, not only compiled.

| Part | isle | maiden | beasts |
|---|---|---|---|
| Start, title menu, clean exit (`smoke.py`) | seen | seen | seen |
| Story text, choices, the 7 videos described in time (`movies.py`) | seen | seen | seen |
| Every option, its values and questions (`options.py`) | seen, except the second delete question | seen | seen |
| Map: walking with arrows, map cursor, stairs and other things as places, objective (`journey.py`) | seen | seen | seen |
| Battle: units, commands, targets, results, level-up | seen | seen | seen, also a fight beside an ally (the gate) |
| Main menu, skills, saving (`menu.py`, `crawl.py`) | seen | seen | seen (heard by `journey.py` and `crawl.py`) |
| Items, equipment, traits, party order (`items.py`) | seen, 3 characters | seen, 3 characters | seen, 1 character |
| Map events: steps left, gold in the corner, name of the place, the view that goes to a card, cards that walk, red borders (`visit.py`) | gold, names | guard rooms (maps 30, 32), monster nest (34) | snowballs (37), names |
| Where every step counts the story takes the long walks away: the way told card by card | - | seen | seen: slates room (26) solved by ear alone (`slates.py`) |
| Effects that stay on a card (bubbles on the sea floor, map 60), cards in the dark, flickering words of the dream world (map 119) | - | seen | - |
| Weather and light over a map, title of the story, credits, game over screen | seen | seen | seen |
| Collection: empty cards, story on the front, locked back | empty cards only | seen | seen |
| Shops: buy, sell, who can wear it, too little gold (`shop.py`) | seen | seen | seen |
| Scenes: portraits, answers that are pictures, movements, effects | portraits, tower question | all of it, also the queen's questions | all of it, also the two puzzles (slabs, map pieces) |
| Monsters described in battle, new places "in sight" | seen | monsters | not met since |
| Options section "Accessibility", F1 help, first-time hints | seen | seen | seen |
| Languages: map, help, menus, options section | French, English | German, Italian, English | Japanese, Spanish, English |
| Gamepad (review, help, map places), through the test harness only | seen | seen | seen |
| Voiced lines left to the voice (opening, English) | seen | seen | seen |
| Card game ("Sala de juegos"), alone against the game (`cards.py`) | seen: a whole match "Con técnicas" | seen: a whole match "Con técnicas" | seen: whole matches "Sencillo" and "Con técnicas", most of the tutorial, giving up |

How far the automatic player got: Isle chapter 1, third town, on the way to "Cueva del oeste"; Maiden past the introduction, at sea ("Interludio");
Beasts chapter 1, "Ciudad de acero". All of it by what the mod says, choosing places with the map cursor.

General rules: no arrow is silent. Where it changes nothing, the selected thing is said again. Confirming on something that cannot be used says so again.

Languages: the mod follows the game's text language (`ModEntry.FollowLanguage`); texts in `src/Game/lang`, videos in `src/Game/movies`, both
checked by `tools/check_lang.py`. Written by Claude, not yet read by native speakers; doubtful words: the names of sets in the card game.

Labels: 0 pictures without one in any game (`tools/check_terrain.py`).

Known gaps:
- Card game: the rules "Con eventos" and "Todo desbloqueado", the joker and event cards are written but not met (not unlocked here). The
  tutorial of Beasts was heard up to the three aces, not to its end. N and M (one player after the other) are refused by the game on
  the player's own turn; E says all of it. In Isle and Maiden the table was opened from the title with the test command `opentable`,
  not yet from a town. Real Ctrl+arrows at the table were not tried.
- Written but never met: a full bag, "nothing to sell", the question when a monster skill changes hands, the back of a collection card once unlocked,
  a reserve in the party screen (more people than places), using one item on everybody.
- Leaving a shop or the equipment screen is quiet for about 2 s, until the shopkeeper speaks or the menu comes back.
- Whirlpools and broken fences are not listed as places.
- Each portrait and monster is described once; kept in `UserData/VoiceOfCardsAccessibility/seen.txt`, like the hints; `settings.txt` beside it holds the settings.
- Not checked: Ctrl+arrows on the result screen and the level-up card, the short hold that only lifts a card.

## The machine

Since 2026-12-20 the work is on another machine (user), a powerful desktop. There are
no performance restrictions here: run the three games at the same time, at the game's own frame rate, and build or extract
while they run. Every load limit of the earlier laptop is void.

`tools/steam.txt` is the only place where the path of the games is written; the build and all tools read it. A new machine needs: that file, `tools/install_loader.ps1`, `tools/playtest/first_run.py`, `tools/build.sh`.

Saves on this machine are test material. Slot 1 of each game is the newest: Isle near the third town, Maiden at sea, Beasts in the first city.
"Continue" lists the automatic save first, which is older. The state from before the tests is in the `backup` folder that carries the date 2026-12-20 and the name of this machine.

## Next steps

1. Card game: what is left is in the known gaps; it comes along when a journey reaches a game room (`until=Sala de juegos`).
2. Play on in all three (`journey.py`). The objectives as the games give them: Isle "Dirigíos a la Cueva del oeste y recuperad el tesoro del
   monstruólogo", Maiden "Id al sur de la isla del fin para buscar la entrada de la isla", Beasts "¡Sigue la pista del chaval!".
3. (done: help, settings, languages, gamepad by harness) Then the real keys and a real gamepad, full playthroughs, release.

## Must be undone before release

- `steam_appid.txt` beside each of the three game programs.
- The Debug builds in the three game folders.
- On the laptop only: the Isle mod that was there before is in `backup/2026-12-20/third-party-mod`; `tools/restore-third-party-mod.ps1`
  puts it back. This desktop never had it.
