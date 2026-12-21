"""newgame.py GAME [steps] : title, checks the greyed-out entry, starts a new game and advances, recording keys, speech
and the screen at each step. Stops on an unknown scene instead of pressing on."""
import sys; sys.stdout.reconfigure(encoding="utf-8"); import pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
gid, steps = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 25
def body(g):
    g.until('title', lambda: g.state()['screen'] == 'title', 60, .1); g.stable_texts(); print('start:', g.spoken())
    g.press('Left'); g.until('speech', lambda: 'position' or 1, 1); g.stable_texts(); print('left of new game:', g.spoken(), '| Ctrl+Up:', g.cmd('review deeper'), '|', g.cmd('review deeper'), '|', g.cmd('review deeper'))
    g.press('Right'); g.stable_texts(); g.spoken()
    for confirm in ('A', 'B'):
        g.press(confirm)
        try: g.until('new game starts', lambda: g.state()['scene'] != 'TitleScene', 8); print('confirm button is', confirm); break
        except TimeoutError: print(confirm, 'did not leave the title; said', g.spoken())
    else: raise RuntimeError('neither A nor B confirms')
    for n in range(steps):
        try: g.stable_texts(12, 5)
        except TimeoutError: pass
        s = g.state(); said = g.spoken(); print(f'{n:2} {s["scene"]}/{s["screen"]}', said or '(silent)')
        if not said or n % 8 == 0: g.shot(f'newgame/{g.id}_{n:02}.png')
        g.press(confirm)
for i, (g, e) in voc.run_each([gid], body).items():
    print('RESULT', i, repr(e) if e else 'ok'); log = pathlib.Path(g.dir, 'MelonLoader', 'Latest.log').read_text('utf-8', 'replace')
    print([l for l in log.splitlines() if 'ERROR' in l or 'WARNING' in l][:6] or 'log clean')
