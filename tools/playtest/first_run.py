"""First start after installing MelonLoader: runs all the games at once until the loader has generated its assemblies,
then closes exactly the processes started here."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, subprocess, threading, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
def one(i):
    d = pathlib.Path(voc.STEAM, voc.FOLDER[i]); log = d / 'MelonLoader' / 'Latest.log'; log.unlink(missing_ok=True); t0 = time.monotonic()
    p = subprocess.Popen([str(d / (voc.FOLDER[i] + '.exe'))], cwd=d); end = 'timeout'
    while time.monotonic() - t0 < 600:
        if 'Support Module Loaded' in (log.read_text('utf-8', 'replace') if log.exists() else ''): end = 'ready'; break
        if p.poll() is not None: end = f'exited, code {p.returncode}'; break
        time.sleep(.5)
    if p.poll() is None:
        subprocess.run(['taskkill', '/PID', str(p.pid)], capture_output=True)  # asks the window to close
        try: p.wait(15)
        except subprocess.TimeoutExpired: p.kill(); p.wait(); end += ', had to be stopped'
    text = log.read_text('utf-8', 'replace') if log.exists() else ''
    print(f"{i}: {end} after {time.monotonic() - t0:.0f} s, {len(list((d / 'MelonLoader' / 'Il2CppAssemblies').glob('*.dll')))} assemblies\n  " +
          '\n  '.join(l for l in text.splitlines() if any(k in l for k in ('Unity Version', 'Game Version', 'rror', 'xception', 'Support Module')))[:1500], flush=True)
ts = [threading.Thread(target=one, args=(i,)) for i in sys.argv[1:] or voc.FOLDER]; [t.start() for t in ts]; [t.join() for t in ts]
