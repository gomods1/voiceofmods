"""make_movies.py: writes src/Game/movies/en.txt from the video tables in NARRATION.md, the only place where the English descriptions are edited, and
brings the printed text from there into es.txt. One line per moment: video | seconds | what the picture shows | text printed in it. Fails on anything
it cannot place, and names the moments that another language does not have yet or has too many."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, re
root = pathlib.Path(__file__).resolve().parents[1]; game = video = None; out = []; seen = {}
for n, l in enumerate((root / 'NARRATION.md').read_text('utf-8').split('\n'), 1):
    if l.startswith('## '): game = {'Isle Dragon Roars': '01', 'Forsaken Maiden': '02', 'Beasts of Burden': '03'}.get(l[3:].strip()); video = None
    elif l.startswith('### '): m = re.match(r'### Video (\d+)', l); video = m and int(m[1])
    elif game and video and (m := re.match(r'\| ([\d.]+) \|(.*)\|(.*)\|\s*$', l)):
        t, picture, text = float(m[1]), m[2].strip(), m[3].strip(); key = f'ca-{game}_mov_scenario_{video:02}'
        assert '|' not in picture + text, f'line {n}: too many columns'
        assert t > seen.get(key, 0), f'line {n}: time {t} is not after {seen.get(key)}'
        if 'not legible' in text or 'ilegible' in text: text = ''
        seen[key] = t; out.append(f'{key}|{t:g}|{picture}|{text}')
missing = [k for g in ('01', '02', '03') for v in range(1, 8) if (k := f'ca-{g}_mov_scenario_{v:02}') not in seen]
assert not missing, f'videos without a table: {missing}'
folder = root / 'src/Game/movies'; head = '# video|second|what is seen|text printed in the video (empty: not copied yet)\n'
rows = [l.split('|') for l in out]
was = {tuple(l.split('|')[:2]): l.split('|')[3] for l in (folder / 'en.txt').read_text('utf-8').split('\n') if l and l[0] != '#'}  # copied from the English videos, not in the tables
(folder / 'en.txt').write_text(head + ''.join(f"{v}|{t}|{p}|{was.get((v, t), '')}\n" for v, t, p, _ in rows), 'utf-8', newline='\n')
for f in sorted(folder.glob('*.txt')):
    if f.stem == 'en': continue
    old = {tuple(l.split('|')[:2]): l.split('|') for l in f.read_text('utf-8').split('\n') if l and l[0] != '#'}; want = {(r[0], r[1]) for r in rows}
    for k in sorted(want ^ set(old)): print(f.name, 'MISSING' if k in want else 'no longer used', *k)
    if f.stem == 'es': f.write_text(head + ''.join(f'{v}|{t}|{old[v, t][2] if (v, t) in old else p}|{x}\n' for v, t, p, x in rows), 'utf-8', newline='\n')
print(len(seen), 'videos,', len(out), 'moments,', sum(not l.rsplit('|', 1)[1] for l in out), 'without printed text')
