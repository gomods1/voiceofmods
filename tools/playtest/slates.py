"""slates.py [seconds]: solves the slates room of Beasts (map 26) from nothing but what is heard: Tab, Enter, arrows. Go there first:
visit.py beasts 26 117 "Down Up"."""
import re, sys, time; sys.stdout.reconfigure(encoding='utf-8', line_buffering=True); import voc
g = voc.attach('beasts'); end = time.monotonic() + float(sys.argv[1] if len(sys.argv) > 1 else 55); D = {'right': (1, 0), 'left': (-1, 0), 'down': (0, 1), 'up': (0, -1)}
KEY = {(1, 0): 'Right', (-1, 0): 'Left', (0, 1): 'Down', (0, -1): 'Up'}
def offset(line):
    x = y = 0
    for n, d in re.findall(r'(\d+) (right|left|down|up)', line): x += int(n) * D[d][0]; y += int(n) * D[d][1]
    return x, y
def places():
    out = []
    g.spoken()
    for _ in range(30):
        g.cmd('cursor next'); h = g.hear(.4, .1)
        if not h or (out and h[0] == out[0]): break
        out.append(h[0])
    return out
def go(x, y):
    """Finds the face-down card at this offset with Tab, asks for the way with Enter and walks it with the arrows. Returns every line heard."""
    for _ in range(30):
        g.cmd('cursor next'); h = g.hear(.4, .1)
        if h and offset(h[0]) == (x, y): break
    else: return ['not found']
    g.cmd('cursor walk'); h = g.hear(1, .2); print('   ', h)
    keys = [k.capitalize() for n, k in re.findall(r'(\d+) (right|left|down|up)', h[0] if h else '') for _ in range(int(n))]
    if not keys: h += settle()
    out = []
    for n, k in enumerate(keys):
        g.press(k); out += settle() if n == len(keys) - 1 else g.hear(3, .3)
    return out or h
def settle():
    heard = []; quiet = 0
    while quiet < 3 and time.monotonic() < end + 10:
        h = g.hear(.8, .3); heard += h; s = g.state()['screen']
        if s in ('story', 'choice') or (not h and s != 'field'): g.press('A'); quiet = 0
        else: quiet = 0 if h else quiet + 1
    return heard
g.cmd('cheat on'); known = {}; first = None
while time.monotonic() < end:
    p = places()
    if not p: settle(); continue
    # what a person does: remember where each pattern lies, counted from the door, and look for its partner
    door = next((offset(l) for l in p if l.startswith('Puerta')), None); dark = [offset(l) for l in p if l.startswith('Face-down') and abs(offset(l)[0]) <= 8]
    if not door: print('no door:', p); break
    lay = {(x - door[0], y - door[1]): (x, y) for x, y in dark}; lay = {q: o for q, o in lay.items() if known.get(q) != 'a wall' and abs(q[0]) <= 2 and q[1] <= 7}  # the room, not what lies face down behind its walls
    print(len(lay), 'face down;', '; '.join(l for l in p if not l.startswith('Face-down')))
    if not lay: break
    names = [known[q] for q in lay if known.get(q)]; pair = first or next((n for n in names if names.count(n) > 1), None)
    q = next((q for q in lay if pair and known.get(q) == pair), None) or next((q for q in lay if q not in known), None)
    if not q: q = next((q for q in lay if known[q] == first), next(iter(lay)))
    h = go(*lay[q]); plate = next((l for l in h if l.startswith('Plate')), None); print('   to', q, '->', h)
    known[q] = 'a wall' if any(l.startswith('Blocked') for l in h) else plate or known.get(q)
    first = None if first or not plate else plate
