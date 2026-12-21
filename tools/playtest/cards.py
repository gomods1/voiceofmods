"""cards.py game [seconds, default 55] [play | rules] [look] [at=MAP:CARD, beside a game room: isle 5, maiden 5] [rule=Sencillo | Con técnicas | Con eventos | Todo desbloqueado] : plays the card game of the game room by what the mod says: advances messages, finds equal
numbers or runs among the cards it hears, picks them, answers yes, throws a card when told to. Goes to the game room first unless it already sits at the table.
Stops at the time limit and can simply be called again to go on. Silence for 9 s is a finding. "look" also
tries the views of the table (E, M, N) the first time the game allows them. Appends everything to re/<game>/cards.log."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, re, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
i = sys.argv[1]; budget = next((int(x) for x in sys.argv[2:] if x.isdigit()), 55); want = 'reglas' if 'rules' in sys.argv else 'Jugar'; rule = next((x[5:] for x in sys.argv if x.startswith('rule=')), 'Sencillo'); g = voc.attach(i); t0 = time.monotonic(); log = open(voc.SHOTS.parent / 're' / i / 'cards.log', 'a', encoding='utf-8')
NUM = {'Ace': 1, 'Jack': 11, 'Queen': 12, 'King': 13}; phase = last = ''; bad = []
def out(x): s = f'{time.monotonic() - t0:5.1f} {x}'; print(s, flush=True); log.write(s + '\n')
zone = lambda: g.cmd('get VoiceOfCards.Game.CardTable.TableReader.Zone')
def hear(first=1.6, quiet=.35):
    global phase, last
    r = g.hear(first, quiet)
    for x in r:
        out('  ' + x); last = x
        if x.startswith('Fase') or 'Elige' in x: phase = x
    return r
def key(b, first=1.6): g.press(b); out(f'[{b}]'); return hear(first)
def card(x):
    x = x.split(': ')[-1]; m = re.match(r'(Joker|\w+ of \w+)(, picked)?$', x)
    return None if not m else (0 if m[1] == 'Joker' else NUM.get(m[1].split()[0]) or int(m[1].split()[0]), m[1], bool(m[2]))
def lap():
    """Every card that can be reached, in order, starting from the one that is lit."""
    r = []
    for _ in range(14):
        said = key('Right', .8); h = [c for c in map(card, said) if c]
        if said and not h: break  # a rival to choose, not a card
        if not h: bad.append('silent: an arrow among the cards'); break
        if any(c[1] == h[-1][1] for c in r): break
        r.append(h[-1])
    return r
def plan(cs):
    ns = [c[0] for c in cs]
    for n in sorted(set(ns), reverse=True):
        if n and ns.count(n) >= 2: return [c[1] for c in cs if c[0] == n][:3]
    for n in sorted(set(ns), reverse=True):
        if n and n + 1 in ns and n + 2 in ns: return [next(c[1] for c in cs if c[0] == k) for k in (n, n + 1, n + 2)]
    j = [c[1] for c in cs if c[0] == 0]; return j[:1] + [max((c for c in cs if c[0]), default=(0, ''))[1]] if j else []
def pick():
    cs = lap(); goal = plan(cs); out(f'   (cards {[c[1] for c in cs]}, takes {goal})')
    if not goal: key('A'); return
    for name in goal:
        for _ in range(16):
            h = [c for c in map(card, key('Right', .8)) if c]
            if not h: return
            if h[-1][1] == name:
                if not h[-1][2]: key('A', 1)
                break
        if zone() == 'question': return
    if zone() in ('hand', 'common'): out('   (all picked and no question)')
def answer():
    no = any(w in last for w in ('Jugar otra vez', 'rendirte'))
    for _ in range(4):
        h = key('Left', 1.2)
        if h and h[-1].startswith('No' if no else 'S'): key('A', 2.5); return
    bad.append(f'question without an answer: {last}'); key('A')
def seat():
    if g.state()['scene'] not in ('FieldScene3D', 'MultiplayScene'):  # the title menu has it too once a match has been played; before that the same call opens it
        g.title(0); out(g.cmd('opentable')); g.until('the game room', lambda: g.state()['scene'] == 'MultiplayScene', 30, .1); hear(12)
    if g.state()['screen'] == 'field':  # else it is already in the middle of the questions
        if at := next((x[3:] for x in sys.argv if x.startswith('at=')), ''): g.cmd('goto ' + at.replace(':', ' ') + ' fresh'); time.sleep(3); hear(2); g.cmd('allrules')
        for _ in range(25):
            if 'Sala de juegos' in g.cmd('cursor next'): break
        else: sys.exit('no game room here')
        g.spoken(); g.cmd('cursor walk'); g.until('the game room', lambda: g.state()['screen'] == 'choice', 30, .1); hear()
        for _ in range(4):
            if any(want in x for x in key('Left')): break
        key('A', 6)
    while (g.state()['scene'] == 'FieldScene3D' or g.state()['screen'] in ('choice', 'none')) and time.monotonic() - t0 < budget:
        if g.state()['screen'] != 'choice':
            if not hear(1.5) and g.state()['screen'] != 'choice': key('A', 3)
            continue
        for n in range(8):  # yes to every question; among the rules the ones asked for; some lists end instead of going round
            if any(x.startswith(('Sí', 'Iniciar', 'Jugar', 'Avanzar', rule)) for x in key('Left' if n < 3 else 'Right')): break
        key('A', 8)
g.cmd('allrules')
if g.state()['scene'] != 'MultiplayScene' or g.state()['screen'] in ('choice', 'none'): seat()
def look():
    F = 'get VoiceOfCards.Game.CardTable.TableReader.Manager.processManager.'; able = lambda: g.cmd(F + 'otherInfoViewCtrl.isSlidePlayerPossive') == 'True'
    here = able(); out(f'   (one player after the other: {here})')
    for k in ('M', 'M', 'N') if here else (): g.cmd('vkey ' + k); out(f'[{k}]'); hear(2.5) or bad.append(f'silent: {k}'); g.shot(f'cards/{i}_{k}.png')
    g.cmd('vkey E'); out('[E]'); hear(3) or bad.append('silent: E'); out(f"   ({g.cmd(F + 'GetGameState')}, one player after the other: {able()})")
    if able() and not here:
        for k in ('M', 'N'): g.cmd('vkey ' + k); out(f'[{k}]'); hear(2.5) or bad.append(f'silent: {k} in the full view'); g.shot(f'cards/{i}_{k}.png')
    g.cmd('vkey E'); out('[E]'); hear(3) or bad.append('silent: back from the full view')
heard = time.monotonic(); looked = 'look' not in sys.argv
while time.monotonic() - t0 < budget and g.state()['scene'] == 'MultiplayScene':
    h = hear(1); z = zone()
    if h: last = h[-1]; heard = time.monotonic()
    if z in ('hand', 'common'):
        if not looked: looked = True; look(); continue
        if 'Fase final' in phase or 'esech' in phase: key('A', 2)
        else: pick()
        heard = time.monotonic()
    elif z == 'question': answer(); heard = time.monotonic()
    elif z == 'menu': key('B')
    else:
        if key('A', 1.5): heard = time.monotonic()
        if time.monotonic() - heard > 9: bad.append(f'silent for 9 s after {last!r}: {g.shot(f"cards/{i}_silent.png")}'); break
out(f"at the end: {g.state()['scene']} {zone() if g.state()['scene'] == 'MultiplayScene' else ''}")
for b in bad: out('FINDING ' + b)
