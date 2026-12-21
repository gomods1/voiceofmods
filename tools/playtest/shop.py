"""shop.py [game, default maiden] [place on the map, default Tienda] [thing to sell first] [equipment to buy] : walks to a shop and tries everything in it by what is heard: every article,
one more and one less, buying the cheapest, an article too dear, selling without confirming, leaving. Buys one thing with the test save's gold.
Screenshots in shots/shop/."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
i = sys.argv[1] if len(sys.argv) > 1 else 'maiden'; place = sys.argv[2] if len(sys.argv) > 2 else 'Tienda'; sell, gear = (sys.argv[3:5] + [None, None])[:2]; g = voc.attach(i); n = 0; silent = 0
def do(b, shot=True):
    global n, silent
    g.spoken(); g.press(b); s = g.hear(); n += 1; silent += not s; print(f"{'  ' if s else '! '}{n:02} {b:5} [{g.state()['screen']}] {' | '.join(s) or 'SILENT'}", flush=True)
    if shot: g.shot(f'shop/{i}_{n:02}.png')
    return ' | '.join(s)
def seek(want, way='Right', most=40):
    """Moves until the wanted words are heard; nothing is ever confirmed on a guess."""
    for _ in range(most):
        s = do(way, False)
        if want in s: return s
    raise RuntimeError(f'{want!r} was not heard')
def price(line): return int(''.join(c for c in line.split(', ')[-1] if c.isdigit()) or 0)
def count(): return int(g.cmd('get VoiceOfCards.Game.Screens.ShopReader.Articles'))
try:
    g.to_map() if g.state()['scene'] != 'FieldScene3D' else g.play_on()
    def look(): return next((t for t in (g.cmd('cursor next') for _ in range(40)) if place in t), None)
    t = look()
    if not t: g.cmd('cursor next'); g.cmd('cursor walk'); g.hear(3); g.play_on(); t = look()  # it stands on that very card: one step away first
    if not t: raise RuntimeError(f'no {place} on this map')
    print('  walking to', t); g.spoken(); g.cmd('cursor walk'); g.until('the shop question', lambda: g.state()['screen'] == 'choice', 60, .1); print('  ', ' | '.join(g.hear()))
    def enter(mode): seek(mode, 'Left'); g.press('A'); g.until('the shop', lambda: g.state()['screen'] == 'shop', 20, .05); s = ' | '.join(g.hear(6)); print('   opened:', s); return s
    def leave():
        for _ in range(6):
            if g.state()['screen'] != 'shop': break
            do('B')
        g.until('the shop question', lambda: g.state()['screen'] == 'choice', 20, .1); print('  ', ' | '.join(g.hear()))
    def first():
        """To the first answer, which must not be the way out."""
        s = ''
        for _ in range(5):
            t = do('Left')
            if not t or t == s: break
            s = t
        if not s or any(w in s for w in ('Olvídalo', 'Anular', 'falta')): raise RuntimeError(f'the first answer is {s!r}')
    if sell:
        enter('Vender'); seek('Objetos'); do('A'); g.hear(3); seek(sell) if sell not in g.cmd('review top') else None; do('A'); g.hear(1.5); do('Right'); first()
        do('A'); g.hear(3); do('A'); g.hear(3); leave()
        opened = enter('Comprar'); gear in opened or seek(gear); print('   details:', ' / '.join(g.cmd('review deeper') for _ in range(9))); do('A'); g.hear(1.5)
        for _ in range(4): do('Right')
        first(); do('A'); g.hear(3); do('Right'); do('A'); g.hear(3); do('Right'); do('A'); g.hear(3); do('Right'); leave(); seek('Marcharse', 'Left'); g.press('A'); print('  ', g.play_on()); print(f'===== {i}: ok, {silent} silent keys'); sys.exit()
    goods = [enter('Comprar').split('. ')[-1]]
    for _ in range(count() - 1): goods.append(do('Right'))
    print('   details:', ' / '.join(g.cmd('review deeper') for _ in range(8)))
    for _ in range(count() - 1): last = do('Left', False)
    print('   details:', ' / '.join(g.cmd('review deeper') for _ in range(6)))
    ask = do('A')
    if '¿Quieres comprar' not in ask: raise RuntimeError('no question: ' + ask)
    seek('Aumentar'); do('A'); seek('Disminuir'); do('A'); seek('Comprar', 'Left'); do('A'); g.hear(1.5); print('   details:', ' / '.join(g.cmd('review deeper') for _ in range(4))); do('A')
    dear = max(goods, key=price); seek(dear.split(', ')[0]); do('A'); do('B')
    for _ in range(4):
        if g.state()['screen'] != 'shop': break
        do('B')
    g.until('the shop question', lambda: g.state()['screen'] == 'choice', 20, .1); print('  ', ' | '.join(g.hear()))
    seek('Vender', 'Left'); g.press('A'); g.until('the shop', lambda: g.state()['screen'] == 'shop', 20, .05); print('   opened:', ' | '.join(g.hear(6)))
    do('Right'); do('A'); do('Right'); do('A'); do('Right'); do('B')
    for _ in range(5):
        if g.state()['screen'] != 'shop': break
        do('B')
    g.until('the shop question', lambda: g.state()['screen'] == 'choice', 20, .1); g.hear(); seek('Marcharse', 'Left'); g.press('A'); print('  ', g.play_on())
    print(f'===== {i}: ok, {silent} silent keys')
except Exception as e: print(f'===== {i}: STOPPED {e!r} {g.state()} {g.shot(f"shop/{i}_stop.png")}')
