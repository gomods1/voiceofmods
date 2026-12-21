"""make_movies.py: writes src/Game/movies.txt from the video tables in NARRATION.md, the only place where the descriptions are edited.
One line per moment: video | seconds | what the picture shows | text printed in it (Spanish). Fails on anything it cannot place."""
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
(root / 'src/Game/movies.txt').write_text('# written by tools/make_movies.py from NARRATION.md; edit there\n' + '\n'.join(out) + '\n', 'utf-8', newline='\n')
print(len(seen), 'videos,', len(out), 'moments,', sum(not l.rsplit('|', 1)[1] for l in out), 'without printed text')
