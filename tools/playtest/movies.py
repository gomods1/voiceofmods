"""movies.py [numbers, default 1] [--games isle,maiden] : plays story videos in every running game at the same time and lists what was said at
which second of the video, beside the time written in src/Game/movies. A screenshot per line goes to shots/movies/."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, re, threading, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
a = sys.argv[1:]; ids = list(voc.FOLDER)
if '--games' in a: k = a.index('--games'); ids = a[k + 1].split(','); del a[k:k + 2]
want = [int(x) for x in a] or [1]; rows = {}  # the times are the same in every language
for l in (voc.SHOTS.parent / 'src/Game/movies/en.txt').read_text('utf-8').split('\n'):
    p = l.split('|')
    if len(p) == 4 and l[0] != '#': rows.setdefault(p[0], []).append((float(p[1]), p[2]))
M = 'get MovieManager.Instance.'; F = M + 'GetMovieView.video.criVideo.player.frameInfo.'
def one(i, out):
    g = voc.attach(i); bad = 0
    def ask(q):
        try: return g.cmd(q)
        except RuntimeError as e:
            if 'pipe closed' in str(e): raise
            return ''
    try:
        if g.state()['scene'] != 'FieldScene3D': g.to_map(); out += ['  on the way: ' + x for x in g.story if x.startswith('TitleScene')]
        names = dict(reversed(l.split(' ', 1)) for l in g.cmd('movies').split('\n') if ' ' in l); out.append(f'  list: {list(names)[:9]}')
        for v in want:
            key = f"ca-{dict(isle='01', maiden='02', beasts='03')[i]}_mov_scenario_{v:02}"; mid = next((n for name, n in names.items() if key in name), None)
            if mid is None: bad += 1; out.append(f'  {key}: not in the list of this game'); continue
            scenes = g.cmd('get UnityEngine.SceneManagement.SceneManager.sceneCount'); g.spoken(); g.cmd(f'movie {mid}'); g.until('the video', lambda: ask(M + 'IsMoviePlay') == 'True', 40, .05); left = list(rows[key]); start = time.monotonic(); heard = 0
            while time.monotonic() - start < 120 and ask(M + 'IsMoviePlay') == 'True' and ask(M + 'IsFinishedMovie') != 'True':
                said = g.spoken()
                if said:
                    n, u = ask(F + 'time'), ask(F + 'tunit'); now = int(n) / int(u) if n.isdigit() and u.isdigit() and int(u) else -1
                    due = left.pop(0)[0] if left else -1; late = now - due; heard += 1; bad += not -0.2 < late < 1; g.shot(f'movies/{i}_{v:02}_{heard:02}.png')
                    out.append(f"  {key[-2:]} {now:6.2f} s (written {due:5.1f}) {' / '.join(said)[:230]}")
                time.sleep(.02)
            bad += len(left); out.append(f'  {key}: {heard} of {len(rows[key])} moments told, {time.monotonic() - start:.0f} s'); g.until('the video scene to close', lambda: ask('get UnityEngine.SceneManagement.SceneManager.sceneCount') == scenes, 30, .05); g.cmd('movie end')
    except Exception as e:
        bad += 1; out.append(f'  STOPPED {e!r}'[:400])
        try: out.append(f"  {g.state()} {g.shot(f'movies/{i}_failed.png')}")
        except Exception as e2: out.append(f'  {e2!r}')
    out.insert(0, f"===== {i}: {'ok' if not bad else f'{bad} problems'}")
res = {i: [] for i in ids}; ts = [threading.Thread(target=one, args=(i, res[i])) for i in ids]
[t.start() for t in ts]; [t.join() for t in ts]
for i in ids: print('\n'.join(res[i]))
