"""extract_land.py <game> [folder regex [--unnamed]]: with a regex, every card picture whose name matches it, to re/<game>/<folder>/; else finds the textures of unnamed field cards in the game's bundles and writes labelled contact
sheets to re/<game>/land/ (game data: for looking at while writing terrain labels, never shipped). Reads only."""
import sys; sys.stdout.reconfigure(encoding='utf-8')
import pathlib, re, time, UnityPy
from PIL import Image, ImageDraw
sys.path.insert(0, str(pathlib.Path(__file__).parent / 'playtest')); import voc
gid = sys.argv[1]; root = pathlib.Path(__file__).resolve().parents[1]; only = re.compile(sys.argv[3]) if len(sys.argv) > 3 else None; out = root / 're' / gid / (sys.argv[2] if only else 'land'); out.mkdir(parents=True, exist_ok=True)
want = {}
for l in (root / 're' / gid / 'cards.tsv').read_text('utf-8').split('\n')[1:]:
    r = l.split('\t')
    if len(r) < 9: continue
    if only:
        tex = r[6].split('@')[0].strip()
        if only.search(tex) and not ('--unnamed' in sys.argv and r[3].strip()): want.setdefault(tex, []).append(r[0])
        continue
    if r[1] not in ('5', '105'): continue
    for tex in ([r[6]] if not r[3].strip() else []) + [r[7]]:
        tex = tex.split('@')[0].strip()
        if tex and 'dummy' not in l: want.setdefault(tex, []).append(r[0])
data = next(pathlib.Path(voc.STEAM, voc.FOLDER[gid]).glob('*_Data')) / 'StreamingAssets'
files = sorted((f for f in data.rglob('*') if f.is_file() and 'Movie' not in f.parts and f.suffix.lower() not in ('.json', '.xml', '.manifest', '.acb', '.awb', '.acf', '.usm')),
               key=lambda f: (not any(k in f.name.lower() for k in ('land', 'field', 'card')), f.stat().st_size))
got, t0, bad, where = {}, time.monotonic(), 0, {}
for f in files:
    if len(got) == len(want): break
    try: env = UnityPy.load(str(f))
    except Exception: bad += 1; continue
    for o in env.objects:
        if o.type.name != 'Texture2D': continue
        try:
            n = o.peek_name()
            if n in want and n not in got:
                im = o.read().image.convert('RGBA'); im.thumbnail((220, 300)); got[n] = im; where[f.name] = where.get(f.name, 0) + 1
        except Exception as e: bad += 1
    del env
names = sorted(got); cols, cw, ch = 7, 230, 335
for s in range(0, len(names), 21):
    part = names[s:s + 21]; sheet = Image.new('RGB', (cols * cw, ((len(part) + cols - 1) // cols) * ch), (90, 90, 90)); d = ImageDraw.Draw(sheet)
    for k, n in enumerate(part):
        x, y = k % cols * cw, k // cols * ch; sheet.paste(got[n], (x + 5, y + 5), got[n])
        d.text((x + 5, y + 308), n.replace('_img_card_', ' '), fill=(255, 255, 255), font_size=13)
    sheet.save(out / f'sheet{s // 21:02}.png')
print(f'{gid}: {len(got)}/{len(want)} textures, {len(files)} files, {bad} unreadable, {time.monotonic() - t0:.0f} s, from {sorted(where.items(), key=lambda x: -x[1])[:4]}')
print('  missing:', sorted(set(want) - set(got)))
