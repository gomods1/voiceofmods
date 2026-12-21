"""effects.py game [part/parts]: plays every effect that scenes use on a portrait of the open scene (walk to somebody first) and photographs it three times.
Result: shots/effects_<game>_<part>.png, one row per effect with its number and file name. For writing src/Game/effects.txt. Effects with the
same file are played in one game only (isle before beasts before maiden)."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import collections, pathlib, re, time
root = pathlib.Path(__file__).resolve().parents[2]; sys.path.insert(0, str(root / 'tools')); sys.path.insert(0, str(pathlib.Path(__file__).parent)); import scenes, voc
from PIL import Image, ImageDraw
def used(g):
    files = dict(l.split(',')[:2] for l in (root / 're' / g / 'maps/effect_mst.bytes').read_text('utf-8-sig').split('\n') if ',' in l)
    return {files.get(e, '?'): e for e in {scenes.value(r[7], 'effectID') for r in scenes.rows(g, 'events.tsv') if r[6] == 'EffectPlay'} if e}
if __name__ == '__main__':
    gid = sys.argv[1]; part, parts = map(int, (sys.argv[2] if len(sys.argv) > 2 else '1/1').split('/')); mine = used(gid)
    for other in {'isle': [], 'beasts': ['isle'], 'maiden': ['isle', 'beasts']}[gid]:
        for f in used(other): mine.pop(f, None)
    todo = sorted(mine.items())[part - 1::parts]; g = voc.attach(gid); W, H = 320, 180; rows = []; t0 = time.monotonic()
    for f, e in todo:
        g.cmd('effect ' + e); row = []; t = time.monotonic()
        for k, at in enumerate((.12, .45, .9)):
            time.sleep(max(0, t + at - time.monotonic())); im = Image.open(g.shot(f'fx_{gid}_{k}.png')).convert('RGB'); w, h = im.size
            row.append(im.resize((W, H)))
        rows.append((e, f, row)); time.sleep(.15)
        if time.monotonic() - t0 > 52: print('stopped after', len(rows), 'of', len(todo)); break
    cols = 3; sheet = Image.new('RGB', (cols * (3 * W + 12), ((len(rows) + 2) // cols) * (H + 22)), 'white'); d = ImageDraw.Draw(sheet)
    for n, (e, f, row) in enumerate(rows):
        x, y = n % cols * (3 * W + 12), n // cols * (H + 22); d.text((x + 4, y + 5), f'{e} {f}', fill='black')
        for k, im in enumerate(row): sheet.paste(im, (x + k * W, y + 20))
    out = root / 'shots' / f'effects_{gid}_{part}.png'; sheet.save(out); print(out, len(rows), 'effects', f'{time.monotonic() - t0:.0f} s')
