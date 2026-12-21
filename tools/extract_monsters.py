"""extract_monsters.py: every monster picture that has no words in src/Game/terrain.txt yet, from all three games, each different picture once.
Result (game data, for looking at only): re/monsters/sheetNN.png and re/monsters/list.tsv (number, file names, names the games give them).
Reads the games' files, never writes there."""
import sys; sys.stdout.reconfigure(encoding='utf-8')
import collections, concurrent.futures as cf, pathlib, re, time
root = pathlib.Path(__file__).resolve().parents[1]; sys.path[:0] = [str(root / 'tools'), str(root / 'tools/playtest')]; import scenes, voc
def base(p): return re.sub(r'(-A3|-ko|-a|_full|_coll|_dlc\d)+$', '', p)
def wanted():
    w = collections.defaultdict(set)
    for g in scenes.GAMES:
        for r in scenes.rows(g, 'cards.tsv'):
            if len(r) > 8 and '_mons-' in r[6]:
                p = r[6].split('@')[0].strip()
                if not scenes.known(p) and '-back-' not in p: w[base(p)].add(r[3].strip())  # frames and the pixel costume are the same monster; "back" are the parts of a giant
    return w
def read(job):
    f, names = job; import UnityPy; from PIL import Image; got = []
    try: env = UnityPy.load(f)
    except Exception: return got
    for o in env.objects:
        if o.type.name != 'Texture2D': continue
        try:
            n = o.peek_name()
            if n in names: im = o.read().image.convert('RGBA'); im.thumbnail((240, 330)); got.append((n, im.size, im.tobytes()))
        except Exception: pass
    return got
if __name__ == '__main__':
    from PIL import Image, ImageDraw
    t0 = time.monotonic(); want = wanted(); jobs = []
    for g in scenes.GAMES:
        data = next(pathlib.Path(voc.STEAM, voc.FOLDER[g]).glob('*_Data')) / 'StreamingAssets'
        jobs += [(str(f), frozenset(want)) for f in data.rglob('*') if f.is_file() and 'Movie' not in f.parts and f.suffix.lower() not in ('.json', '.xml', '.manifest', '.acb', '.awb', '.acf', '.usm') and f.stat().st_size > 20000]
    jobs.sort(key=lambda j: -pathlib.Path(j[0]).stat().st_size); pics = {}
    with cf.ProcessPoolExecutor(12) as pool:
        for got in pool.map(read, jobs):
            for n, size, b in got: pics.setdefault(n, Image.frombytes('RGBA', size, b))
    def look(im): # a small grey fingerprint of the middle; frames differ between the games
        w, h = im.size; bg = Image.new('RGBA', im.size, 'white'); bg.alpha_composite(im); return list(bg.convert('RGB').crop((w // 8, h // 8, w * 7 // 8, h * 7 // 8)).resize((14, 18)).tobytes())
    groups = []
    for n in sorted(pics):
        f = look(pics[n]); hit = next((g for g in groups if sum(abs(a - b) for a, b in zip(g[1], f)) / len(f) < 9), None)
        if hit: hit[0].append(n)
        else: groups.append(([n], f))
    out = root / 're/monsters'; out.mkdir(parents=True, exist_ok=True); [f.unlink() for f in out.glob('sheet*.png')]; cols, cw, ch, per = 8, 250, 270, 32
    for s in range(0, len(groups), per):
        part = groups[s:s + per]; sheet = Image.new('RGB', (cols * cw, -(-len(part) // cols) * ch), (120, 120, 120)); d = ImageDraw.Draw(sheet)
        for k, (ns, _) in enumerate(part):
            im = pics[ns[0]]; x, y = k % cols * cw, k // cols * ch; sheet.paste(im, (x + 5, y + 20), im); d.text((x + 5, y + 4), f'{s + k}: {re.sub("_img_card_mons", "", ns[0])}', fill='white')
        sheet.save(out / f'sheet{s // per:02}.png')
    (out / 'list.tsv').write_text('\n'.join(f'{k}\t{" ".join(ns)}\t{" / ".join(sorted({x for n in ns for x in want[n] if x}))}' for k, (ns, _) in enumerate(groups)), 'utf-8')
    print(f'{len(want)} files without words, {len(pics)} found in {len(jobs)} files, {len(groups)} different, {time.monotonic() - t0:.0f} s')
