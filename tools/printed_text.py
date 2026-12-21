"""printed_text.py lang : the text printed on the cards in the videos of one language (en fr de it jp es), cut out and put on sheets for reading: re/translate/printed_<lang>_N.png,
in the order they come, each with its video and second ("2-05 12.3": Maiden, video 5, at 12.3 s). A text can come twice. The last piece of a video is its closing card.
Reads the games' files, changes nothing. Game data: never commit the pictures."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import concurrent.futures as cf, pathlib, subprocess, time
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
root = pathlib.Path(__file__).resolve().parents[1]; W, H, FPS = 960, 540, 3
def cards(f):
    """The light, slightly yellow areas that are as big as a card."""
    r, g, b = (f[..., i].astype(np.int16) for i in range(3)); m = (r > 135) & (g > 125) & (b > 85) & (r - b > 4) & (r - b < 95) & (abs(r - g) < 40)
    m = nd.binary_closing(m, iterations=5); lab, n = nd.label(m); return [s for i, s in enumerate(nd.find_objects(lab), 1) if (s[0].stop - s[0].start) > 110 and (s[1].stop - s[1].start) > 130 and (lab[s] == i).mean() > .45]
def one(job):
    path, label, last = job; raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-vf', f'fps={FPS},scale={W}:{H}', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdin=subprocess.DEVNULL, capture_output=True).stdout
    v = np.frombuffer(raw, np.uint8).reshape(-1, H, W, 3); best = []
    for f in v:
        grey = f.mean(2); top = (0, None)
        for s in cards(f):
            c = grey[s]; h, w = c.shape; inner = c[h // 6:h - h // 6, w // 12:w - w // 12]; dark = (inner < 95).mean()
            if .008 < dark < .3:
                score = np.abs(np.diff(inner, axis=1)).mean() * inner.size ** .5
                if score > top[0]: top = (score, s)
        best.append(top)
    x = np.array([b[0] for b in best]); peak = np.median(x[x > 0]) if (x > 0).any() else 1; out = []
    for k in range(len(x)): # the sharpest moment within 1.3 s on both sides: cards come and go with the camera between them
        a, b = max(0, k - 4), min(len(x), k + 5)
        if x[k] > .35 * peak and x[k] == x[a:b].max() and (not out or k - out[-1][0] > 2): out.append((k, Image.fromarray(v[k][best[k][1]]).copy()))
    end = min(len(v) - 1, int((last + 2) * FPS)); out.append((end, Image.fromarray(v[end][H // 8:H * 7 // 8, W // 5:W * 4 // 5]).copy()))
    return [(f'{label} {k / FPS:.1f}', im) for k, im in out]
if __name__ == '__main__':
    sys.path.insert(0, str(root / 'tools/playtest')); import voc
    lang = sys.argv[1]; t0 = time.monotonic(); last = {}
    for l in (root / 'src/Game/movies/en.txt').read_text('utf-8').split('\n'):
        if l and l[0] != '#': last[l.split('|')[0]] = float(l.split('|')[1])
    jobs = [(str(next(pathlib.Path(voc.STEAM, voc.FOLDER[{'01': 'isle', '02': 'maiden', '03': 'beasts'}[n[3:5]]]).glob(f'*_Data/StreamingAssets/Movie/steam/{lang}/{n}-{lang}.usm'))), f'{n[4]}-{n[-2:]}', t) for n, t in last.items()]
    with cf.ProcessPoolExecutor(8) as p: pics = [x for got in p.map(one, jobs) for x in got]
    (root / 're/translate').mkdir(parents=True, exist_ok=True); font = ImageFont.truetype('arial.ttf', 20); per = 36
    for old in (root / 're/translate').glob(f'printed_{lang}_*.png'): old.unlink()
    for s in range(0, len(pics), per):
        sheet = Image.new('RGB', (6 * 262, 6 * 262), 'black'); d = ImageDraw.Draw(sheet)
        for k, (name, im) in enumerate(pics[s:s + per]):
            x, y = k % 6 * 262, k // 6 * 262; d.text((x + 4, y + 1), name, fill='yellow', font=font)
            w, h = im.size; im = im.crop((0, h // 9, w, h - h // 9)); q = min(258 / im.width, 236 / im.height); sheet.paste(im.resize((int(im.width * q), int(im.height * q)), Image.LANCZOS), (x + 2, y + 24))
        sheet.save(root / f're/translate/printed_{lang}_{s // per + 1}.png')
    print(lang, len(pics), 'pieces on', (len(pics) + per - 1) // per, 'sheets', f'{time.monotonic() - t0:.0f} s')
