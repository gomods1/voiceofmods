"""flee.py game [map card]: brings about a random event beside the piece (harness command `encounter`) until it is a fight, looks through the commands
for fleeing and tries it. Prints everything heard. With a map and a card it goes there first; load a save afterwards."""
import re, sys, time; sys.stdout.reconfigure(encoding='utf-8', line_buffering=True); import voc
g = voc.attach(sys.argv[1]); t0 = time.monotonic(); M = 'get BaseSceneManager.Instance.GetActive.'; W = ('Huir', 'Escapar', 'Flee', 'Fuite', 'Fuga', 'Flucht')
def say(*x): print(f'{time.monotonic() - t0:5.1f}', *x)
def field(limit=25):
    end = time.monotonic() + limit
    while time.monotonic() < end and (s := g.state()['screen']) not in ('field', 'battle'):
        h = g.hear(1, .3); say(s, h) if h else g.press('A')
        if any('options' in x for x in h): g.press('Right'); say('Right', g.hear(2, .6)); g.press('A')
    return g.state()['screen']
if len(sys.argv) > 3: say(g.cmd(f'goto {sys.argv[2]} {sys.argv[3]} fresh')); time.sleep(3); field()
for n in range(12):
    r = g.cmd('encounter'); near = [i for i, d in re.findall(r'(\d+)\((\d+)\)', r) if d == '1'][:1]; say(r[:120])
    if near: g.cmd('cursor close'); [g.press(k) for k in ('Up',)]; say(g.hear(3, .8))
    else: g.cmd(f'goto {g.cmd(M + "mapID")} {re.findall(chr(92) + "d+", r)[1]}'); time.sleep(3)
    for k in ('Down', 'Left', 'Right'):
        if g.state()['screen'] != 'field': break
        g.press(k); say(k, g.hear(3, .8))
    if field() == 'battle': break
if g.state()['screen'] != 'battle': sys.exit('no fight came')
say('fight', g.hear(10, 4))
def key(k, first=3, quiet=.8): g.press(k); say(k, g.hear(first, quiet))
for w in ('open', 'next', 'next', 'next', 'close'): g.cmd('help ' + w); say('help', g.hear(1.5, .4))
for k in ('X', 'Right', 'Right', 'Up', 'A', 'B', 'X'): key(k)  # the details: every card turned round
key('Plus'); g.shot(f'flee_{sys.argv[1]}.png')
for k in ('Right', 'Left', 'B', 'Plus'): key(k)
for _ in range(6):  # flee, let the dice fall, read the outcome, go on
    key('A', 5, 2.5); s = g.state()['screen']
    if s != 'battle': say(s, g.hear(5, 2)); break
