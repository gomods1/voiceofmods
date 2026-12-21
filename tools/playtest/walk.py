"""walk.py [game...] : takes every game to its first map at the same time (continue, or a new game) and checks the arrow keys:
each way must move the piece, or say what blocks it. Uses sessions begun with 'cli.py start' and leaves them open."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, threading, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
S = 'get BaseSceneManager.Instance.GetActive.'
def one(i, out):
    g = voc.attach(i); bad = 0; heard = []
    try:
        out.append(g.to_map())
        g.shot(f'walk/{i}_start.png')
        for way, back in (('Right', 'Left'), ('Left', 'Right'), ('Up', 'Down'), ('Down', 'Up')) * 2:
            g.play_on(180)  # a step can open a story event: play it first
            a = g.cmd(S + 'playerInfo.CurrentMapCardID'); heard = g.spoken(); g.arrow(way); heard = []
            def answered(): heard.extend(g.spoken()); return heard
            try: g.until('an answer', answered, 4, .05)
            except TimeoutError: pass
            b = g.cmd(S + 'playerInfo.CurrentMapCardID'); ok = a != b or any('locked' in h for h in heard); bad += not ok
            out.append(f"  {way:5} {a} -> {b} {'ok ' if ok else 'BAD'} {heard or '(silent)'}")
        g.play_on(180)
        for c in ('next', 'next', 'previous', 'home', 'right', 'up', 'left', 'down', 'close'):
            out.append(f"  cursor {c:8} {g.cmd('cursor ' + c)!r} | Ctrl+Up: {g.cmd('review deeper')!r}")
        def expect(what, act, test, timeout=6):
            nonlocal bad
            g.spoken(); act(); got = []
            def ok(): got.extend(g.spoken()); return test(got)
            try: g.until(what, ok, timeout, .05); good = True
            except TimeoutError: good = False; bad += 1
            out.append(f"  {what}: {'ok ' if good else 'BAD'} {got}")
        expect('objective key', lambda: g.press('X'), lambda h: h and g.state()['screen'] == 'objective')
        expect('back to the map', lambda: g.press('B'), lambda h: g.state()['screen'] == 'field')
        g.play_on(180); n = 12  # the glowing card if there is one, else the nearest place
        goal = next((c for c in (g.cmd('cursor next') for _ in range(n)) if 'glowing' in c), None) or (g.cmd('cursor home') and g.cmd('cursor next'))
        told = len(g.story); out.append(f'  goal: {goal}')
        expect('walk there', lambda: g.cmd('cursor walk'), lambda h: any('Walking' in x for x in h) and (len(h) > 1 or g.state()['screen'] != 'field'), 30)
        out.append('  ' + g.play_on(240) + ''.join(f'\n    {x}' for x in g.story[told:]))
    except Exception as e:
        bad += 1; out.append(f'  FAILED {e!r}')
        try: out.append('  running: ' + g.cmd('fsm').replace('\n', '\n    '))
        except Exception as e3: out.append(f'  (no fsm list: {e3!r})')
        try: out.append(f"  {g.state()} {g.shot(f'walk/{i}_failed.png')}\n  texts: {[l.split(' = ', 1)[1] for l in g.cmd('texts').split(chr(10)) if ' = ' in l][:12]}")
        except Exception as e2: out.append(f'  (and no screenshot: {e2!r})')
    pathlib.Path(voc.SHOTS.parent, 're', i, 'opening.log').write_text('\n'.join(getattr(g, 'story', [])), 'utf-8')
    out.insert(0, f'===== {i}: {"ok" if not bad else f"{bad} problems"}')
ids = sys.argv[1:] or list(voc.FOLDER); res = {i: [] for i in ids}; t0 = time.monotonic()
ts = [threading.Thread(target=one, args=(i, res[i])) for i in ids]; [t.start() for t in ts]; [t.join() for t in ts]
for i in ids: print('\n'.join(res[i]))
print(f'{time.monotonic() - t0:.0f} s'); sys.exit(any('ok' not in res[i][0] for i in ids))
