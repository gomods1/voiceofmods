"""fight.py game group map card [seconds] [open] [details]: meets a certain group of monsters (re/<game>/fights.tsv, harness command `fights <file>`; * is a boss)
at a card with random events and fights with the first skill, printing everything heard. Pictures: shots/fight_<game>_N.png whenever a card of the
game master is told. Load a save afterwards."""
import re, sys, time; sys.stdout.reconfigure(encoding='utf-8', line_buffering=True); import voc
i, group, m, card = sys.argv[1:5]; T = float(sys.argv[5]) if len(sys.argv) > 5 else 80; g = voc.attach(i); t0 = time.monotonic(); shots = 0
def show(h):
    global shots
    for l in h:
        print(f'{time.monotonic() - t0:5.1f}', l)
        if re.match(r'Carta de evento|Event', l): g.shot(f'fight_{i}_{shots}.png'); shots += 1
g.spoken(); print(g.cmd(f'fight {group}')[:90], '|', g.cmd('encounter')[:20], '|', g.cmd(f'goto {m} {card} fresh')); time.sleep(3)
ways = ['Down', 'Left', 'Right', 'Up', 'Up', 'Right'] * 5; end = time.monotonic() + 40
while g.state()['screen'] != 'battle' and time.monotonic() < end:
    show(g.hear(1, .4)); s = g.state()['screen']
    if s == 'field': g.press(ways.pop(0))
    elif s != 'battle': g.press('A')
if g.state()['screen'] != 'battle': sys.exit('no fight came')
end = time.monotonic() + T; heard = time.monotonic(); turns = 0
if 'open' in sys.argv:  # one picture a second of how the fight opens
    for n in range(18): g.shot(f'open_{i}_{n:02}.png'); show(g.hear(1, .9)); print('     ', g.cmd('get BaseSceneManager.Instance.GetActive.sceneState'), g.cmd('get BaseSceneManager.Instance.GetActive.gmEventState'))
while time.monotonic() < end and g.state()['screen'] == 'battle':
    h = g.hear(1.2, .5); show(h)
    if h: heard = time.monotonic()
    if any("'s turn." in l for l in h): turns += 1
    if turns == 4 and 'details' in sys.argv:  # every card turned round
        turns += 1
        for k in ('X', 'Right', 'Right', 'Up', 'X'): g.press(k); show([k] + g.hear(3, .8)); g.shot(f'detail_{i}.png') if k == 'Up' else None
    if g.cmd('get BaseSceneManager.Instance.GetActive.battleSelectState') in ('SelectWait', 'LoopEenemySelect') and not h or time.monotonic() - heard > 5: g.press('A'); heard = time.monotonic()
show(g.hear(5, 2)); print('after:', g.state()['screen'])
