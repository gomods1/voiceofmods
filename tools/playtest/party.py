"""party.py [game...]: the party screen with more people than places. Lets every hero join (harness command `join`), then swaps one in front with one of
the reserve. Pictures: shots/party_<game>_N.png. Load a save afterwards."""
import concurrent.futures as cf, sys, time; sys.stdout.reconfigure(encoding='utf-8'); import voc
def run(i):
    g = voc.attach(i); o = [i, g.cmd('join ' + {'isle': '1010 1020 1030 1040 1050', 'maiden': '1010 1011 1020 1021 1022 1030', 'beasts': '1010 1020 1030 1040'}[i])]; n = 0
    def key(k, t=3): g.press(k); h = g.hear(t, .7); o.append(f'  {k:5} {h}'); return h
    h = key('Plus', 5)
    for _ in range(6):
        if any('Formación' in l for l in h): break
        h = key('Right')
    for _ in range(6):
        if any(l.startswith('Grupo') for l in h): break
        h = key('Down')
    key('A')
    def look():
        nonlocal n; g.shot(f'party_{i}_{n}.png'); n += 1; o.append('        ' + ' / '.join(g.cmd('review deeper') for _ in range(6))[:400]); g.spoken()
    look()
    for k in ('Right', 'Down', 'Right', 'Up', 'A', 'Down', 'Right'): key(k)  # one of the first row for one of the second
    look(); key('A'); look()
    for k in ('Down', 'A', 'Up', 'Right'): key(k)  # and the other way round
    look(); key('A'); look()
    for k in ('Left', 'Right', 'B', 'B', 'B'): key(k)
    return '\n'.join(o)
with cf.ThreadPoolExecutor(3) as p:
    for r in p.map(run, sys.argv[1:] or list(voc.FOLDER)): print(r)
