"""menu.py [game...] : the skills screen and saving, by what is heard. Writes to save slot 3 twice (empty or used). Needs a game whose main
menu the story has unlocked. No key may stay silent, and a saved slot must be read once, with its data. Exit code = failing games."""
import re, sys, time, pathlib, threading; sys.stdout.reconfigure(encoding='utf-8'); sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
def run(i, out):
    g = voc.attach(i); silent = 0
    def do(k, s=2, quiet=False):
        nonlocal silent; g.press(k); h = g.hear(s); silent += not h and not quiet; out.append(f'  {k:5} {h} [{g.state()["screen"]}]'); return ' '.join(h)
    def field():
        for _ in range(8):
            if g.state()['screen'] == 'field': g.hear(1); return
            do('B', quiet=True)
        raise RuntimeError('cannot leave the menu')
    def open_(word):
        t = do('Plus', 3, True)
        for k in ('Right',) * 6:
            if word in t: return
            t = do(k)
        if word not in t: raise RuntimeError(f'{word!r} was not heard')
    if g.state()['screen'] != 'field': g.to_map() # already on the map when another test ran before
    g.spoken(); open_('cnicas'); do('A'); do('A')
    for k in ('Right', 'Down', 'Up'): do(k)
    field(); open_('Guardar'); t = do('A')
    for _ in range(4):
        if 'Ranura 3' in t: break
        t = do('Right')
    for _ in range(2):
        q = do('A')
        if not q.endswith('Sí'): raise RuntimeError(f'not on yes: {q!r}')
        g.press('A'); t0 = time.time(); got = []
        g.until('the saved slot', lambda: got.extend(g.spoken()) or any(re.search(r'\d\d:\d\d:\d\d', x) for x in got), 15, .05); out.append(f'  saved, heard after {time.time() - t0:.1f} s: {got}')
        if len(got) != 1 or 'empty' in got[0]: raise RuntimeError('the saved slot was not read once, with its data')
    field()
    if silent: raise RuntimeError(f'{silent} silent keys')
res = {}
def safe(i):
    out = []
    try: run(i, out); res[i] = ('ok', out)
    except Exception as e: res[i] = (f'FAILED {e!r}', out)
ts = [threading.Thread(target=safe, args=(i,)) for i in (sys.argv[1:] or ['isle', 'maiden'])]; [t.start() for t in ts]; [t.join() for t in ts]
for i, (r, out) in res.items(): print(f'===== {i}: {r}'); print('\n'.join(out))
sys.exit(sum(r != 'ok' for r, _ in res.values()))
