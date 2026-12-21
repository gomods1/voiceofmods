"""visit.py game map card "Right Up ..." [seconds] [-no]: jumps to a card of a map as it lies at first and walks from there; prints everything heard,
the cards that move and those with a red border, and draws the map (R = red border, G = somebody or a thing). map "-": goes on from where the piece is.
Questions are answered with the first answer, with -no the second. The real entrance of a map is in events.tsv: MapMove mapID=... cardID=...
Leave a map whose cards lie wrongly before jumping to it again: the game files the map that is left. Never save after it."""
import sys, os; sys.stdout.reconfigure(encoding='utf-8'); sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import voc,time
game,m,c,path=sys.argv[1:5]; g=voc.attach(game); S='get BaseSceneManager.Instance.GetActive.'; t0=time.monotonic(); limit=float(sys.argv[5]) if len(sys.argv)>5 else 90
def left(): return limit-(time.monotonic()-t0)
def cards(): return [x.split('\t') for x in g.cmd('cards').replace('\x1e','\n').split('\n')]
def me(r): return r[0][0].split()[-1]
def show(r):
    a=me(r); red={x[0] for x in r[1:] if 'glowing red' in x[6]}; xs=sorted({float(x[1]) for x in r[1:]}); ys=sorted({float(x[2]) for x in r[1:]})
    for y in ys:
        row=[]
        for q in xs:
            here=[x for x in r[1:] if float(x[1])==q and float(x[2])==y]
            if not here: row.append('    '); continue
            x=max(here,key=lambda x:('land' not in x[5],int(x[3]))); k='*' if x[0]==a else 'R' if any(h[0] in red for h in here) else '#' if 'wall' in x[4] else '?' if 'back' in x[4] else '.'
            row.append(k+('G' if 'land' not in x[5] else ' ')+' ')
        print(f'{y:5}',''.join(f'{z:4}' for z in row))
if g.state()['scene']!='FieldScene3D': sys.exit('the piece is not on a map now')
if m!='-':
    g.cmd('speed 2'); print(g.cmd(f'goto {m} {c} fresh')); time.sleep(3)
    while left()>0 and g.cmd(S+'mapInfo.MapID')!=m: time.sleep(.3)
    time.sleep(1.5)
def settle():
    quiet=0
    while left()>0 and quiet<2:
        h=g.hear(.7); s=g.state()['screen']
        for l in h: print('     ',l)
        if s=='choice': print('      [choice]'); g.press(ANSWER) if ANSWER else None; time.sleep(.5); g.press('A'); quiet=0; continue
        if s=='field': quiet+=1
        elif not h: g.press('A'); quiet=0
        else: quiet=0
ANSWER='Right' if '-no' in sys.argv else 'Left'
settle(); g.cmd('speed 1'); r=cards(); print(r[0]); show(r)
for d in path.split():
    if left()<4: break
    g.press(d); print('>>',d); settle(); r=cards(); print('    on',me(r),'movers',[(x[0],x[1],x[2],x[6][:40]) for x in r[1:] if 'land' not in x[5]][:4],'red',sorted(x[0] for x in r[1:] if 'glowing red' in x[6]))
show(r); g.shot(game+'_visit.png')
