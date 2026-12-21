"""All the games at once: start, hooks, scene order, then walks the title menu and checks every spoken line against the
card text really on screen. smoke.py [game...]  Exit code = failing games."""
import sys; sys.stdout.reconfigure(encoding="utf-8"); import re, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
flat = lambda s: re.sub(r'\W+', '', s.replace('\\n', '')).lower()
def body(g):
    last = ['?']; g.said = []; g.checks = []
    def at_title():
        s = g.state()
        if s['scene'] != last[0]: g.note('scene', s['scene'] or 'none'); last[0] = s['scene']
        return s['screen'] == 'title'
    try: g.until('title screen', at_title, 60, .1)
    except TimeoutError: g.texts = g.cmd('texts'); g.shot(f'smoke/{g.id}_stuck.png'); raise
    def heard(): g.said += g.spoken(); return len(g.said) > n
    def speech(what): # new speech, or None when the game had nothing to move to
        try: g.until(what, heard, 4, .05); return g.said[-1]
        except TimeoutError: return None
    n = 1; speech('first focus'); g.texts = g.stable_texts(); g.shot(f'smoke/{g.id}_title.png')
    cards = [flat(l.split(' = ', 1)[1]) for l in g.texts.split('\n') if 'CardTitle = ' in l]; g.cards = len(cards)
    for way in ['Right'] * len(cards) + ['Left'] * len(cards):
        n = len(g.said); g.press(way); s = speech(way); g.checks.append((way, s))
        if s and not any(flat(s).startswith(c) for c in cards): raise AssertionError(f'said {s!r}, which is on no card')
    missing = [c for c in cards if not any(flat(x).startswith(c) for x in g.said)]
    if missing: raise AssertionError(f'cards never spoken: {missing}')
ids = sys.argv[1:] or list(voc.FOLDER); bad = 0
for i, (g, e) in voc.run_each(ids, body).items():
    log = pathlib.Path(g.dir, 'MelonLoader', 'Latest.log').read_text('utf-8', 'replace')
    trouble = [l for l in log.splitlines() if re.search(r'error|exception|failed|not found', l, re.I) and 'RemoteAPI' not in l]
    print(f'===== {i}: {"FAIL " + repr(e) if e else "ok"}'); bad += bool(e)
    print('\n'.join(l for l in g.log if 'key' not in l)); print('patched:', re.findall(r'Patched (\S+)', log), '| log trouble:', trouble[:5] or 'none')
    print('cards on screen:', getattr(g, 'cards', None), '| spoken:', g.said); print('keys:', [f'{w}: {s}' for w, s in g.checks])
    if e: print('texts:\n' + getattr(g, 'texts', '(none)')[:2500])
sys.exit(bad)
