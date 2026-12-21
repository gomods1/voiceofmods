"""album.py game [first section] [how many]: the collection with everything found (harness command `album`; the save stays as it is): in every section the first cards, one opened,
turned to its back and leafed through. Pictures: shots/album_<game>_<section>.png."""
import sys; sys.stdout.reconfigure(encoding='utf-8', line_buffering=True); import voc
def run(i, first=0, many=9):
    g = voc.attach(i); g.cmd('album')
    class Out:
        def append(self, l): print(l)
    o = Out()
    for _ in range(8):
        if g.state()['screen'] == 'field': break
        g.press('B'); g.hear(1.5, .4)
    def key(k, t=2.2): g.press(k); h = g.hear(t, .45); o.append(f'    {k:5} {[l[:230] for l in h]}'); return h
    h = key('Plus', 5)
    for _ in range(6):
        if any('Colección' in l for l in h): break
        h = key('Right')
    name = h[-1]; seen = []
    for _ in range(first): name = key('Down')[-1]
    while name not in seen and len(seen) < many:
        seen.append(name); o.append('== ' + name); key('A', 4)
        for k in ('Right', 'Right'): key(k)
        key('A', 5); o.append('    keys: ' + g.cmd('guide').replace('\n', ' | ')[:200]); g.shot(f'album_{i}_{len(seen)}.png'); o.append('    details ' + ' / '.join(g.cmd('review deeper')[:160] for _ in range(4))); g.spoken()
        for k in ('A', 'X', 'Right', 'Y'): key(k, 3)
        for _ in range(5):
            if name in key('B', 2.5): break
        h = key('Down'); name = h[-1] if h else ''
run(sys.argv[1], *map(int, sys.argv[2:]))
