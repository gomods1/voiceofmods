"""options.py [--games isle,maiden] : from the title, every section, entry and value of the options in every running game at the same time, with
what was said and a screenshot of each in shots/options/. It looks only: nothing is confirmed, so no setting changes."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
ids = sys.argv[sys.argv.index('--games') + 1].split(',') if '--games' in sys.argv else list(voc.FOLDER)
(voc.SHOTS / 'options').mkdir(parents=True, exist_ok=True); L = 'get MainMenu.Instance.inputHandler'
def one(g, out):
    g.title(2); g.hear(.3); g.press('A'); n = 0
    def who(): return g.cmd(L).split(' ')[0]
    def told(what, said): out.append(f"{'  ' if said else '! '}{what}: {' / '.join(said) or 'SILENT'}")
    told('options', g.hear())
    for sec in range(5):
        if sec:
            g.press('Right'); told(f'== section {sec + 1}', g.hear())
        seen = set()
        for entry in range(9):
            here = who(); g.press('A'); said = g.hear(); inside = who(); n += 1; g.shot(f'options/{g.id}_{n:02}.png')
            told(f'  {n:02} {here} > {inside}', said)
            if inside != here:
                count = int(g.cmd(L + '.buttonList.Length'))
                for v in range(1, count): g.press('Right'); told(f'       value {v + 1} of {count}', g.hear()); g.shot(f'options/{g.id}_{n:02}_{v + 1}.png')
                g.press('B'); g.until('the way back', lambda: who() == here and g.cmd(L + '.isListening') == 'True', 10, .05); told('       back', g.hear())
            g.press('Down'); said = g.hear(1)
            if not said or said[-1] in seen: break  # the end, or (Beasts) round to the first entry again
            seen.add(said[-1])
            told('   next', said)
import threading
res = {i: [] for i in ids}
def run(i):
    g = voc.attach(i)
    try: one(g, res[i])
    except Exception as e: res[i].append(f"! STOPPED {e!r}"[:300] + f" {g.state()} {g.shot(f'options/{i}_failed.png')}")
ts = [threading.Thread(target=run, args=(i,)) for i in ids]; [t.start() for t in ts]; [t.join() for t in ts]
for i in ids: print(f"===== {i}: {sum(l.startswith('!') for l in res[i])} silent or stopped"); print('\n'.join(res[i]))
