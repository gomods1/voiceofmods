"""scene.py game map card event page [seconds]: goes to an event of any map and hears it out. Numbers: tools/scenes.py, re/<game>/events.tsv
(map, card, event, page). The story jumps, so load a save afterwards and never save here."""
import sys,time; sys.stdout.reconfigure(encoding='utf-8'); sys.path.insert(0,'tools/playtest'); import voc
i,m,card,ev,page=sys.argv[1:6]; T=float(sys.argv[6]) if len(sys.argv)>6 else 50; g=voc.attach(i); t0=time.monotonic(); M='get BaseSceneManager.Instance.GetActive.mapInfo.MapID'
def say(t):
    end=time.monotonic()+t; n=0
    while time.monotonic()<end:
        for l in g.spoken(): print(f'  {time.monotonic()-t0:5.1f} [{g.state()["screen"]}] {l}',flush=True); n+=1
        time.sleep(.04)
    return n
for _ in range(12):
    if g.state()['screen']=='field': break
    g.press('A'); say(1)
g.spoken(); print(g.cmd(f'goto {m} {card}')); 
while g.cmd(M)!=m and time.monotonic()-t0<18: time.sleep(.2)
time.sleep(2.5)
for _ in range(14):
    if g.state()['screen']=='field': time.sleep(.6)
    if g.state()['screen']=='field': break
    g.press('A'); time.sleep(.8)
g.spoken(); print(g.cmd(f'force {ev} {page}')); 
for d in('Left','Right','Up','Down'):
    g.press(d); time.sleep(.9)
    if g.state()['screen']!='field': break
    back={'Left':'Right','Right':'Left','Up':'Down','Down':'Up'}[d]; g.press(back); time.sleep(.9)
    if g.state()['screen']!='field': break
print('--- scene'); quiet=0
while time.monotonic()-t0<T:
    n=say(1.6); s=g.state()['screen']
    if s=='field':
        quiet+=1
        if quiet>2: print('back on the map'); break
        continue
    quiet=0
    if s=='choice': g.press('Left'); say(.9); g.press('A'); continue  # the first or the only answer
    if not n: g.press('A')
