"""probe.py "step" ... [--games isle,maiden] : the same steps in every running game at the same time, each answer as soon as it comes.
Steps: a button name (A, Plus, Left...), 'title N' (wait for the title menu and go to entry N: 0 continue, 1 new game, 2 options), 'play' (story until the piece can move), 'shot NAME', or any pipe command such as 'get ...'."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, threading, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
a = sys.argv[1:]; ids = list(voc.FOLDER)
if '--games' in a: i = a.index('--games'); ids = a[i + 1].split(','); del a[i:i + 2]
BUTTONS = 'A B X Y L R ZL ZR Plus Minus Left Right Up Down'.split()
def one(n, out):
    try:
        g = voc.attach(n); g.spoken()
        for s in a:
            w = s.split()
            try:
                if w[0] in BUTTONS: g.press(*w[:1], *(int(x) for x in w[1:])); r = f"{g.hear()} | {g.state()['screen']}"
                elif w[0] == 'play': r = g.play_on(180)
                elif w[0] == 'title': g.title(int(w[1])); r = g.hear()
                elif w[0] == 'shot': r = g.shot(f'{w[1]}_{n}.png')
                else: r = g.cmd(s)
            except (RuntimeError, TimeoutError) as e: r = 'ERR ' + str(e).split('\n')[0][:200]
            out.append(f'  > {s}\n    ' + str(r).rstrip().replace('\n', '\n    '))
    except Exception as e: out.append(repr(e)[:300])
res = {n: [] for n in ids}; ts = [threading.Thread(target=one, args=(n, res[n])) for n in ids]
[t.start() for t in ts]; [t.join() for t in ts]
for n in ids: print('##', n); print('\n'.join(res[n]))
