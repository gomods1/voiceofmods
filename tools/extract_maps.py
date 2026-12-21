"""extract_maps.py [game...] [list]: copies the binary text assets of the games (maps with their events) to re/<game>/maps/. "list" only counts
them by name. Reads the games' files, never writes there; the result is game data and stays out of the repository. All games at once."""
import sys; sys.stdout.reconfigure(encoding='utf-8')
import collections, pathlib, re, subprocess, time
sys.path.insert(0, str(pathlib.Path(__file__).parent / 'playtest')); import voc
ids = [x for x in sys.argv[1:] if x in voc.FOLDER]
if len(ids) != 1:
    ps = [subprocess.Popen([sys.executable, __file__, i, *(x for x in sys.argv[1:] if x == 'list')], stdin=subprocess.DEVNULL) for i in ids or voc.FOLDER]
    sys.exit(max(p.wait() for p in ps))
import UnityPy
gid = ids[0]; t0 = time.monotonic(); out = pathlib.Path(__file__).resolve().parents[1] / 're' / gid / 'maps'; out.mkdir(parents=True, exist_ok=True)
data = next(pathlib.Path(voc.STEAM, voc.FOLDER[gid]).glob('*_Data')); n = collections.Counter(); size = collections.Counter(); first = {}; bad = 0
files = [f for f in (*data.rglob('*.bundle'), *data.glob('*.assets'), *(data / 'StreamingAssets').rglob('*')) if f.is_file() and 'Movie' not in f.parts and f.suffix.lower() not in ('.json', '.xml', '.acb', '.awb', '.acf', '.usm', '.md')]
for f in dict.fromkeys(files):
    try: env = UnityPy.load(str(f))
    except Exception: bad += 1; continue
    for o in env.objects:
        if o.type.name != 'TextAsset': continue
        a = o.read(); b = a.m_Script.encode('utf-8', 'surrogateescape') if isinstance(a.m_Script, str) else bytes(a.m_Script)
        k = re.sub(r'\d+', '#', a.m_Name); n[k] += 1; size[k] += len(b); first.setdefault(k, (a.m_Name, f.name, b[:16].hex()))
        if 'list' not in sys.argv and re.match(r'Pack\d+_map|.*[Ee]ffect', a.m_Name): (out / (a.m_Name + '.bytes')).write_bytes(b)
print(f'{gid}: {sum(n.values())} text assets in {len(files)} files, {bad} unreadable, {time.monotonic() - t0:.0f} s\n' + '\n'.join(f'   {c:5} {size[k]:>10} bytes  {k}  {first[k]}' for k, c in n.most_common(12)), flush=True)
