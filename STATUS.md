# Status

Read this first. Last updated 2026-12-21 (fifth session on the desktop; stopped in the middle at the user's wish, everything is committed and pushed). The code is on github.com/gomods1/voiceofmods (public).

## Current state

Debug build of this date is in the three game folders. "Seen" means heard in the running game, not only compiled.

| Part | isle | maiden | beasts |
|---|---|---|---|
| Start, title menu, clean exit (`smoke.py`) | seen | seen | seen |
| Story text, choices, the 7 videos described in time (`movies.py`) | seen | seen | seen |
| Every option, its values and questions (`options.py`) | seen, except the second delete question | seen | seen |
| Map: walking with arrows, map cursor, stairs and other things as places, objective (`journey.py`) | seen | seen | seen |
| Battle: units, commands, targets, results, level-up | seen | seen | seen, also a fight beside an ally (the gate) |
| Battle: fleeing (odds, dice, outcome), details of every card (E), bosses, event cards of the game master, dice of skills (`flee.py`, `fight.py`) | seen, fled | seen, fled | seen, fled and failed; a giant made of 12 cards, a hero knocked out, game over |
| Main menu, skills, saving (`menu.py`, `crawl.py`) | seen | seen | seen (heard by `journey.py` and `crawl.py`) |
| Items, equipment, traits, party order (`items.py`) | seen, 3 characters | seen, 3 characters | seen, 1 character |
| Party with a reserve (`party.py`), picked from either row | seen (3 + 2 heroes) | does not happen in the game (4 places; its title is a placeholder) | does not happen (4 places) |
| Skills: which tray, swapping, the monsters' skills with stars and who uses them, the question when one changes hands (`skills.py`) | seen (own skills) | seen (own skills; monster skills not reached) | seen, all of it |
| Name entry, the question after it (`scene.py`) | seen | seen | seen |
| Map events: steps left, gold in the corner, name of the place, the view that goes to a card, cards that walk, red borders (`visit.py`) | gold, names | guard rooms (maps 30, 32), monster nest (34) | snowballs (37), names |
| Where every step counts the story takes the long walks away: the way told card by card | - | seen | seen: slates room (26) solved by ear alone (`slates.py`) |
| Effects that stay on a card (bubbles on the sea floor, map 60), cards in the dark, flickering words of the dream world (map 119) | - | seen | - |
| Weather and light over a map, title of the story, credits, game over screen | seen | seen | seen |
| Collection, everything unlocked by `album` (`album.py`): items, monsters, people, both sides of a story, videos | seen, also the ten numbered cards | seen | seen |
| Shops: buy, sell, who can wear it, too little gold (`shop.py`) | seen | seen | seen |
| Scenes: portraits, answers that are pictures, movements, effects | portraits, tower question | all of it, also the queen's questions | all of it, also the two puzzles (slabs, map pieces) |
| Monsters described in battle, new places "in sight" | seen | monsters | not met since |
| Options section "Accessibility", F1 help, first-time hints | seen | seen | seen |
| Languages: map, help, menus, options section | French, English | German, Italian, English | Japanese, Spanish, English |
| Gamepad (review, help, map places), through the test harness only | seen | seen | seen |
| Voiced lines left to the voice (opening, English) | seen | seen | seen |
| Card game ("Sala de juegos"), alone against the game (`cards.py`) | seen: a match "Con técnicas"; from a town: the tutorial up to the three aces | seen: a match "Con técnicas"; from a town: the tutorial to the end of its explanations | seen: "Sencillo", "Con técnicas", several turns of "Con eventos" with event cards, most of the tutorial, giving up |

How far the automatic player got: Isle chapter 1, third town, on the way to "Cueva del oeste"; Maiden past the introduction, at sea ("Interludio");
Beasts chapter 1, "Ciudad de acero". All of it by what the mod says, choosing places with the map cursor.

General rules: no arrow is silent. Where it changes nothing, the selected thing is said again. Confirming on something that cannot be used says so again.

Languages: the mod follows the game's text language (`ModEntry.FollowLanguage`); texts in `src/Game/lang`, videos in `src/Game/movies`, both
checked by `tools/check_lang.py`. Written by Claude, not yet read by native speakers; doubtful words: the names of sets in the card game.

Labels: 0 pictures without one in any game (`tools/check_terrain.py`).

Known gaps:
- Descriptions of pictures and movements do not wait for the game master's voice (next step 1).
- Card game: the joker, "Todo desbloqueado" and the very end of a match "Con eventos" are written but not met; the harness command `allrules`
  (sent by `cards.py`) makes them choosable. The tutorial was not heard to its last turn. N and M (one player after the other) are refused by
  the game on the player's own turn; E says all of it. Real Ctrl+arrows at the table were not tried.
- Name entry: a name that is too long, forbidden or empty was not tried (`submit <name>` types it, `submit` confirms).
- Written but never met: a full bag, "nothing to sell", using one item on everybody, monster skills in Maiden (which hero has them is not known yet).
- The dice are told when they lie still, up to 6 s after they were let go: heard, but not measured whether it feels late.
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

1. Descriptions wait for the voice (was about to begin, nothing of it is written). Only where the voice speaks the language of the texts, so that
   the mod leaves the line to it. `GameSoundManager.Instance().IsPlay(CriSoundProcess.Type.Voice, index)` tells whether a line is still playing; the index is
   the argument of `VoicePlay`, which `Voice.AfterPlay` already sees (check in the running game that it is the same number). Plan: `Voice.Speaking` (the
   line that `Speaks()` has just accepted is still playing); in `StoryWatcher`, `Show` and `TellMove` put their text in a short queue while it is
   true; said in order as soon as the voice pauses, at most the last three, the rest stays in the story buffer; never hold back answers to a key,
   questions or the choice. Try it with English texts and English voice (openings: `newgame.py`), then Japanese.
2. Card game: "Todo desbloqueado" with a joker, one match "Con eventos" to its end:
   `cards.py beasts 170 "rule=Todo desbloqueado"`, `cards.py isle 170 at=5:34`, `cards.py maiden 170 at=5:116` (repeat to go on).
3. Magic and fire effects in a real scene; the name entry with a bad name; Maiden's monster skills.
4. Play on in all three (`journey.py`). The objectives as the games give them: Isle "Dirigíos a la Cueva del oeste y recuperad el tesoro del
   monstruólogo", Maiden "Id al sur de la isla del fin para buscar la entrada de la isla", Beasts "¡Sigue la pista del chaval!".
5. With the game in front, so only with the user: F1, F2, Tab, arrows and Ctrl+arrows with real keys, typing a name, a real gamepad, the Japanese voice.
6. Release: `tools/release.py`, try the zip on a clean game folder (hidden console, first start), then undo the list below. The user decides on
   a licence for the mod itself. Native speakers have not read the texts yet.

## Not from this project

`settings.json` in the project folder (52 bytes, empty fields url, token, last_channel) is written by another program, again and again (2026-12-21 07:03 and 12:04). It is kept
out of git through `.git/info/exclude` and was not touched.

## Must be undone before release

- `steam_appid.txt` beside each of the three game programs.
- The Debug builds in the three game folders.
- `shots/`, `re/translate/`, `dist/` hold only test pictures, logs and drafts of these sessions (ignored by git); they can be deleted.
- On the laptop only: the Isle mod that was there before is in `backup/2026-12-20/third-party-mod`; `tools/restore-third-party-mod.ps1`
  puts it back. This desktop never had it.
