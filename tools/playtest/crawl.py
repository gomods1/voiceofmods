"""crawl.py [game...] : opens every card of every section of the main menu, moves about inside, and reports what is said for each key. Looks only:
never confirms a question, never saves, loads, sells, throws away or leaves the game. Pictures in shots/crawl/."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, threading
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
NO = ('Guardar', 'Cargar', 'ítulo', 'Salir', 'Opciones', 'Ajustes')
def run(i, out):
    g = voc.attach(i); n = [0]
    def do(k, s=1.5): g.press(k); h = g.hear(s); out.append(f'  {k:5} {"" if h else "! SILENT "}{h} [{g.state()["screen"]}]'); return h[-1] if h else ''
    def look(what): n[0] += 1; g.shot(f'crawl/{i}_{n[0]:02}.png'); out.append(f'        picture {n[0]:02} {what}; details: ' + ' / '.join(g.cmd('review deeper') for _ in range(5))); g.spoken()
    def back(to):
        for _ in range(5):
            h = do('B', 2)
            if h == to: return True
            if g.state()['screen'] == 'field': return False
        return False
    if g.state()['screen'] != 'field': g.to_map()
    g.spoken(); g.press('Plus'); h = g.hear(4); out.append(f'  Plus  {h}'); seen = set()
    if g.state()['screen'] != 'menu': out.append('  no menu yet'); return
    for section in range(5):
        out.append(f'-- section {section + 1}: {h}'); cards = []; t = (h or [''])[-1]
        for _ in range(8):
            if t in cards or not t: break
            cards.append(t); look(t)
            if not any(x in t for x in NO) and t not in seen:
                seen.add(t); a = do('A', 2.5)
                if a and a != t:
                    look(a[:60]); [do(k) for k in ('Right', 'Right', 'Down', 'Down', 'Up', 'Left')]; look('after moving')
                    b = do('A', 2.5); look('second A: ' + b[:60])
                    if b or g.state()['screen'] != 'menu': [do(k) for k in ('Right', 'Down')]
                if not back(t): raise RuntimeError(f'could not get back to {t}')
            t = do('Down')
        for _ in range(len(cards) - 1): do('Up')
        g.press('Right'); h = g.hear(2); out.append(f'  Right {h}')
    for _ in range(6):
        if g.state()['screen'] == 'field': break
        do('B')
res = {i: [] for i in sys.argv[1:] or ['isle', 'maiden']}
def safe(i):
    try: run(i, res[i])
    except Exception as e: res[i].append(f'STOPPED {e!r}')
ts = [threading.Thread(target=safe, args=(i,)) for i in res]; [t.start() for t in ts]; [t.join() for t in ts]
for i, o in res.items(): print(f'===== {i}: {sum("SILENT" in x for x in o)} silent'); print('\n'.join(o))
