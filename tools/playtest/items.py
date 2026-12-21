"""items.py [game...] : the item screen by what is heard: the actions, on whom, examining, the question before throwing away (answered no), the worn
and the spare equipment. Uses up one potion when somebody is hurt. Pictures in shots/items/."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, threading
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
def run(i, out):
    g = voc.attach(i)
    def do(k, s=2): g.press(k); h = g.hear(s); out.append(f'  {k:5} {"" if h else "! SILENT "}{h} [{g.state()["screen"]}]'); return h[-1] if h else ''
    def look(n): g.shot(f'items/{i}_{n}.png'); out.append(f'        {n}; details: ' + ' / '.join(g.cmd('review deeper') for _ in range(7))); g.spoken()
    def out_():
        for _ in range(10):
            if g.state()['screen'] == 'field': g.hear(1); return
            g.press('B'); g.hear(1.5)
        raise RuntimeError('cannot leave the menu')
    def open_(section, card):
        out_(); g.press('Plus'); h = g.hear(4); out.append(f'-- {section}, {card}')
        for _ in range(6):
            if section in h: break
            g.press('Right'); h = g.hear(2)
        else: raise RuntimeError(section)
        t = h[-1]
        for _ in range(6):
            if t == card: return
            g.press('Down'); t = (g.hear(1.5) or [''])[-1]
        raise RuntimeError(card)
    if g.state()['screen'] != 'field': g.to_map()
    open_('Cartas', 'Objetos'); do('A'); do('A'); look('actions'); do('Right'); do('Right'); do('Right'); do('Left'); do('Left')
    do('A'); look('on whom'); do('Right'); do('A', 4); look('used'); g.hear(1); out_()
    open_('Cartas', 'Objetos'); do('A'); do('A'); do('Right'); do('A'); look('examined'); do('B'); do('Right'); do('Right'); do('A'); look('throw away'); do('Right'); do('Left'); do('B'); out_()
    open_('Cartas', 'Equipo'); do('A'); do('A'); look('gear'); out_()
    open_('Cartas', 'Importante'); do('A'); out_()
    open_('Formación', 'Rasgos'); do('A'); out_()
    open_('Formación', 'Técnicas'); do('A'); look('skills under the portrait'); out_()
    open_('Formación', 'Equipo'); do('A'); look('portrait'); do('A'); look('worn'); do('Right'); do('Right'); do('Right'); do('Left'); do('Left'); do('Left'); do('Down'); look('spare'); do('Right'); do('Left'); do('B', 5); out_()
    open_('Formación', 'Grupo'); do('A'); do('A'); look('picked up'); do('Right'); do('B'); out_()
    open_('Colección', 'Objetos'); do('A'); do('A'); look('collection'); do('B'); out_()
res = {i: [] for i in sys.argv[1:] or voc.FOLDER}
def safe(i):
    try: run(i, res[i])
    except Exception as e: res[i].append(f'STOPPED {e!r}')
ts = [threading.Thread(target=safe, args=(i,)) for i in res]; [t.start() for t in ts]; [t.join() for t in ts]
for i, o in res.items(): print(f'===== {i}: {sum("SILENT" in x for x in o)} silent'); print('\n'.join(o))
