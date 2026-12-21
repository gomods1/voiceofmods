"""check_lang.py [code...] : are the translations whole? Every key of en.json, the same {slots}, the same number of lines, nothing left empty; every line of the videos.
Lists texts that are the same as in English, to be looked at (some are right). Exit code 1 when something is missing."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import json, pathlib, re
root = pathlib.Path(__file__).resolve().parents[1] / 'src/Game'; en = json.loads((root / 'lang/en.json').read_text('utf-8')); bad = 0
def movies(c): f = root / f'movies/{c}.txt'; return [l.split('|') for l in f.read_text('utf-8').split('\n') if l and l[0] != '#'] if f.exists() else None
for c in sys.argv[1:] or ['es', 'fr', 'de', 'it', 'jp']:
    f = root / f'lang/{c}.json'; err = []
    if not f.exists(): print(c, 'NO FILE', f.name); bad = 1; continue
    try: d = json.loads(f.read_text('utf-8'))
    except Exception as e: print(c, 'NOT JSON', e); bad = 1; continue
    err += [f'missing {k}' for k in en if k not in d] + [f'unknown {k}' for k in d if k not in en]
    for k in en:
        if k not in d: continue
        if not d[k].strip(): err.append(f'empty {k}')
        if sorted(re.findall(r'\{\w+\}', en[k])) != sorted(re.findall(r'\{\w+\}', d[k])): err.append(f'slots {k}: {d[k]}')
        if en[k].count('\n') != d[k].count('\n'): err.append(f'lines {k}')
        if k.startswith('help.') and '\n' in en[k] and any((':' in a) != (':' in b or '：' in b) for a, b in zip(en[k].split('\n'), d[k].split('\n'))): err.append(f'colon {k}')
    a, b = movies('en'), movies(c)
    if b is None: err.append('no videos')
    elif [x[:2] for x in a] != [x[:2] for x in b] or any(len(x) != 4 or not x[2].strip() for x in b): err.append('videos: lines, times or columns differ')
    same = [k for k in en if d.get(k) == en[k] and re.search('[a-z]{3}', re.sub(r'\{\w+\}', '', en[k]))]
    print(f'{c}: {len(d)}/{len(en)} texts, {len(err)} errors, {len(same)} the same as English: {", ".join(same[:25])}'); [print('  ', e) for e in err[:30]]; bad |= bool(err)
sys.exit(bad)
