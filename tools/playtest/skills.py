"""skills.py [game...]: the monsters' skills in the menu: the hero who fights with them joins (harness command `join`), takes one, swaps one, asks
for one that somebody else uses. Beasts and Maiden only. Load a save afterwards."""
import concurrent.futures as cf, sys; sys.stdout.reconfigure(encoding='utf-8'); import voc
def run(i):
    g = voc.attach(i); o = [i, g.cmd('join ' + {'maiden': '1010 1020 1030', 'beasts': '1010 1020 1030 1040'}[i])]
    def key(k, t=3.5): g.press(k); h = g.hear(t, .8); o.append(f'  {k:5} {h}'); return h
    h = key('Plus', 5)
    for _ in range(6):
        if any('Formación' in l for l in h): break
        h = key('Right')
    for _ in range(6):
        if any('Técnicas' in l for l in h): break
        h = key('Down')
    h = key('A')
    for _ in range(4):
        if any(n in l for l in h for n in ('Izar',)): break
        h = key('Right')
    for k in ('A', 'Right', 'Left', 'A', 'Down', 'Right', 'Right', 'A'): key(k)  # two into use
    for k in ('A', 'Right', 'Left', 'A', 'A', 'Down', 'Right', 'A'): key(k)     # the two swapped, then one for another from below
    for k in ('A', 'Down', 'Left', 'A', 'A', 'B', 'B', 'B', 'B'): key(k)        # one that somebody else uses: a question
    return '\n'.join(o)
with cf.ThreadPoolExecutor(3) as p:
    for r in p.map(run, sys.argv[1:] or ['beasts']): print(r)
