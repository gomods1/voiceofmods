"""Dumps each game's card table and interface texts to re/<game>/, all games at once."""
import sys; sys.stdout.reconfigure(encoding="utf-8"); import pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
def one(g):
    g.until('title ready', lambda: 'isInput' if g.state()['scene'] == 'TitleScene' and g.cmd('get BaseSceneManager.Instance.GetActive.view.isInput') == 'True' else None, 90)
    print(g.id, g.cmd(f"tables {voc.SHOTS.parent / 're' / g.id}"))
bad = 0
for i, (g, e) in voc.run_each(sys.argv[1:] or ['isle', 'maiden', 'beasts'], one).items():
    if e: bad += 1; print(i, 'FAIL', repr(e))
sys.exit(bad)
