"""steps.py game step... : a few steps by hand, printing everything heard with its scene and screen. Steps: press:X (pad button), hold:X, v:KEY (keyboard key),
wait:SECONDS, shot:NAME, or any command of the test harness (state, fsm, get:Path.To.Value)."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import pathlib, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
g = voc.attach(sys.argv[1])
def out(t):
    end=time.monotonic()+t; last=time.monotonic()
    while time.monotonic()<end:
        x=g.spoken()
        if x:
            s=g.state(); last=time.monotonic()
            for l in x: print(f"   {time.monotonic()-t0:5.1f} [{s['scene']}/{s['screen']}] {l}")
        time.sleep(.05)
s0=g.state(); t0=time.monotonic()
for c in sys.argv[2:]:
    k,_,v=c.partition(':'); print('>',c, flush=True)
    if k=='press': g.press(v); out(1.2)
    elif k=='v': g.cmd('vkey '+v); out(1.6)
    elif k=='hold': g.press(v,120); out(1.2)
    elif k=='wait': out(float(v))
    elif k=='shot': print(g.shot(v+'.png'))
    else:
        try: print(g.cmd((k+' '+v).strip()))
        except RuntimeError as e: print(str(e)[:600])
print(g.state())
