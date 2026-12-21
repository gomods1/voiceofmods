"""again.py [game...] [slot=1] [nobuild] [save, in slot 1 before closing] : the whole loop for a change: closes the games it started, builds, starts them and loads a save up to the map.
A running game holds the mod's file, so a build beside it cannot be deployed."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import os, pathlib, subprocess, threading, time
here = pathlib.Path(__file__).parent; sys.path.insert(0, str(here)); import voc
a = sys.argv[1:]; ids = [x for x in a if x in voc.FOLDER] or list(voc.FOLDER); slot = next((x[5:] for x in a if x.startswith('slot=')), '1'); t0 = time.monotonic()
def cli(*w): r = subprocess.run([sys.executable, str(here / 'cli.py'), *w], stdin=subprocess.DEVNULL, capture_output=True, text=True, encoding='utf-8', errors='replace'); return (r.stdout + r.stderr[-300:]).strip()
if 'save' in a:
    ts = [threading.Thread(target=lambda i=i: print(i, 'saved', cli(i, 'save')[-60:], flush=True)) for i in ids]; [t.start() for t in ts]; [t.join() for t in ts]
def build(**env):
    r = subprocess.run(['sh', str(here.parent / 'build.sh'), 'Debug', *ids], stdin=subprocess.DEVNULL, capture_output=True, text=True, encoding='utf-8', errors='replace', env={**os.environ, **env})
    if r.returncode: print(r.stdout[-2500:]); sys.exit('the build failed; the games were left as they are')
    return r.stdout[-2500:]
if 'nobuild' not in a: build(NoDeploy='true')  # MSBuild reads the variable: compiled while the games still run, so a mistake costs no restart
print(cli('stop', *ids), flush=True)
if 'nobuild' not in a: print(build())
print(cli('start', *ids), flush=True)
def one(i):
    g = voc.attach(i)
    try: r = g.to_map(limit=80, stall=25, slot=slot)
    except Exception as e: r = repr(e)
    print(f'{i}: {r} {g.state()["screen"]} after {time.monotonic() - t0:.0f} s', flush=True)
ts = [threading.Thread(target=one, args=(i,)) for i in ids]; [t.start() for t in ts]; [t.join() for t in ts]
