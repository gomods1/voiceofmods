"""journey.py [seconds, kept strictly; under 120 the menu is not tried] [game...] [until=place] [speed=4 and cheat, only to get somewhere] : plays every running game at the same time through the mod's own speech and map cursor. Goes to the
glowing card, else a named place or an exit it has not used, else turns the nearest unknown card; confirms its way through stories and fights; then tries the
objective key and the main menu, and saves in slot 1. Every key answered with silence is reported. With until= it stops, without trying the menu, as soon as that place is on the map, or those words have been said.
Writes re/<game>/journey.log (as it goes) and shots/journey/."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import json, pathlib, random, re, threading, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
a = [x for x in sys.argv[1:] if not x.startswith(('until=', 'speed=')) and x != 'cheat']; speed = next((x[6:] for x in sys.argv if x.startswith('speed=')), '1'); until = next((x[6:] for x in sys.argv if x.startswith('until=')), None); budget = int(a.pop(0)) if a and a[0].isdigit() else 240; ids = a or list(voc.FOLDER)
S = 'get BaseSceneManager.Instance.GetActive.'; AT = 'get VoiceOfCards.Game.MapCursor._at'
def one(i, out):
    log = pathlib.Path(voc.SHOTS.parent, 're', i, 'journey.log'); g = voc.attach(i); g.story = []; speed != '1' and g.cmd('speed ' + speed); 'cheat' in sys.argv and g.cmd('cheat on'); end = time.monotonic() + budget; memo = pathlib.Path(voc.SHOTS.parent, 're', i, 'been.json'); been, leads = ({tuple(k.split()): v for k, v in d.items()} for d in (json.loads(memo.read_text()) if memo.exists() else [{}, {}])); bad = []; steps = 0; lost = 0; fights = 0; saved = time.monotonic(); kept = []
    def visit(m, n): been[(m, n)] = been.get((m, n), 0) + 1; memo.write_text(json.dumps([{' '.join(k): v for k, v in d.items()} for d in (been, leads)]))
    maps = lambda: {k[0] for k in been}
    def hear(first=2.5, quiet=.4):
        r, t = [], time.monotonic(); last = t
        while time.monotonic() - (last if r else t) < (quiet if r else first):
            x = g.spoken()
            if x: r += x; last = time.monotonic()
            time.sleep(.03)
        return r
    def key(b, where, silent_ok=False):
        g.spoken(); g.press(b); h = hear()
        if not h and not silent_ok: bad.append(f'silent: {b} {where}')
        out.append(f"  {where:12} {b:6} {' | '.join(h) or '(silent)'}"); return h
    try:
        if g.state()['scene'] not in ('FieldScene3D', 'BattleScene'): g.to_map()
        else:
            try: g.play_on(limit=budget)
            except TimeoutError as e:
                if 'not reached in' not in str(e): raise
        while time.monotonic() < end:
            places = {}; seen = set()
            for _ in range(20):
                t = g.cmd('cursor next'); n = g.cmd(AT)
                if n in seen or n == '-1': break
                seen.add(n)
                if 'Sala de juegos' not in t and not t.startswith('Blocked'): places[n] = t  # the card game has a player of its own (cards.py)
            if not places:  # nothing marked, for anybody: look around by hand
                if lost > 25: bad.append('no place in sight after 25 steps by hand'); break
                lost += 1; g.cmd('cursor close'); g.press(random.choice(('Left', 'Right', 'Up', 'Down'))); time.sleep(.5); continue
            lost = 0
            if until and any(until in t for t in [*places.values(), *g.story]): g.cmd('cursor close'); out.append(f'  reached {until} after {steps} walks'); out.insert(0, f'===== {i}: {len(bad)} findings'); out += [f'  FINDING {b}' for b in dict.fromkeys(bad)]; return
            m = g.cmd(S + 'mapID')
            rank = lambda n: (0 if 'glowing' in places[n] else 3 if 'Face-down' in places[n] else 1 if 'exit' not in places[n] else 2)
            worth = lambda n: (been.get((m, n), 0) + (3 if leads.get((m, n)) in maps() else 0), rank(n))  # the place seen least often; a way back to a map it knows comes late
            goal = min(places, key=worth)
            if worth(goal)[0] >= 12: bad.append(f'nowhere new on map {m}: {list(places.values())}; last: {g.story[-1:]}'); g.shot(f'journey/{i}_nowhere.png'); break
            visit(m, goal)
            for _ in range(20):
                if g.cmd(AT) == goal: break
                g.cmd('cursor next')
            at = g.cmd(S + 'playerInfo.CurrentMapCardID'); told = len(g.story); g.spoken(); g.cmd('cursor walk'); steps += 1
            # where the story allows no long walks the mod tells the way instead: walk it card by card
            for way in [l for l in g.hear(.4, .1) if 'one card at a time' in l]:
                for key in [k.capitalize() for n, k in re.findall(r'(\d+) (right|left|down|up)', way) for _ in range(int(n))]:
                    if g.state()['screen'] != 'field': break
                    g.press(key); g.hear(1.5, .2)
            try: g.until('the walk', lambda: g.state()['screen'] != 'field' or g.cmd(S + 'playerInfo.CurrentMapCardID') != at or g.cmd(S + 'mapID') != m, 8, .05)
            except TimeoutError: visit(m, goal); visit(m, goal); bad.append(f'no walk to {places[goal]!r}: {g.spoken()}'); continue
            try: g.play_on(limit=max(end - time.monotonic(), 1), settle=.6)
            except RuntimeError as e:
                if 'pipe closed' in str(e): raise
                bad.append(f'{e}')
            except TimeoutError as e:
                if 'not reached in' in str(e): break  # the time is up in the middle of a story or a fight: the next run goes on from there
                if g.state()['scene'] != 'TitleScene': raise
                kept += g.story; bad.append(f'back at the title after {g.story[-3:]}'); g.to_map(); been.clear(); told = 0; continue
            if g.cmd(S + 'mapID') != m: leads[(m, goal)] = g.cmd(S + 'mapID'); leads[(g.cmd(S + 'mapID'), g.cmd(S + 'playerInfo.CurrentMapCardID'))] = m; visit(*(g.cmd(S + 'mapID'), g.cmd(S + 'playerInfo.CurrentMapCardID')))  # not straight back through the same door
            log.write_text('\n'.join(kept + g.story), 'utf-8')
            if time.monotonic() - saved > 240 and g.state()['screen'] == 'field': saved = time.monotonic(); s = g.save(1); g.story.append(f'--- saved: {s}')
            new = g.story[told:]; fights += any('Battle. Enemies' in x for x in new)
            if not new: bad.append(f'nothing said after walking to {places[goal]!r}')
            if any(re.search(r'\$|<[a-z/]|[{}]|Card without a name|nivel \b0\b', x) for x in new): bad += [f'odd text: {x}' for x in new if re.search(r'\$|<[a-z/]|[{}]|Card without a name', x)]
        if g.state()['screen'] == 'field': g.cmd('cursor close')
        out.append(f'  {steps} walks, {fights} fights, {len(g.story)} lines')
        if until or budget < 120 or g.state()['screen'] != 'field':
            out += [f'    {x}' for x in g.story[-12:]]; log.write_text('\n'.join(kept + g.story), 'utf-8'); out.insert(0, f'===== {i}: {len(bad)} findings'); out += [f'  FINDING {b}' for b in dict.fromkeys(bad)]; return
        h = key('X', 'objective'); h or g.shot(f'journey/{i}_objective.png'); g.press('B'); g.play_on(60)
        g.spoken(); g.press('Plus'); h = hear(5); out.append(f"  menu         Plus   {h} {g.state()['screen']}")
        if g.state()['screen'] == 'menu':
            for n in range(4):
                for _ in range(3): key('Down', f'section {n + 1}')
                g.shot(f'journey/{i}_menu{n}.png'); key('Right', f'section {n + 1}')
            key('A', 'skills'); g.shot(f'journey/{i}_skills.png'); out.append('    details: ' + ' / '.join(g.cmd('review deeper') for _ in range(7)))
            key('A', 'skill list'); key('Right', 'skill list'); key('Down', 'skill list'); g.shot(f'journey/{i}_skilllist.png')
            for _ in range(5):
                if g.state()['screen'] == 'field': break
                g.press('B'); hear(1.5)
            out.append(f'  saved: {g.save(1)}')
    except Exception as e:
        bad.append(f'STOPPED {e!r}'[:500])
        try: out.append(f"  {g.state()} {g.shot(f'journey/{i}_failed.png')}\n  running: " + g.cmd('fsm').replace('\n', '\n    ')[:1500])
        except Exception as e2: out.append(f'  (no details: {e2!r})')
    log.write_text('\n'.join(kept + g.story), 'utf-8')
    out.insert(0, f'===== {i}: {len(bad)} findings'); out += [f'  FINDING {b}' for b in dict.fromkeys(bad)]
res = {i: [] for i in ids}; t0 = time.monotonic(); ts = [threading.Thread(target=one, args=(i, res[i])) for i in ids]
[t.start() for t in ts]
for i, t in zip(ids, ts): t.join(); print('\n'.join(res[i]), flush=True)
print(f'{time.monotonic() - t0:.0f} s')
