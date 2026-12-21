"""Every unnamed field card of every game must have a terrain label, or a picture that the game does not ship."""
import sys; sys.stdout.reconfigure(encoding='utf-8')
import json, pathlib, re
R = pathlib.Path(__file__).resolve().parents[1]; bad = 0
rules = dict(l.split(' = ') for l in (R / 'src/Game/terrain.txt').read_text('utf-8').splitlines() if ' = ' in l and l[0] != '#')
words = json.loads((R / 'src/Game/lang/en.json').read_text('utf-8'))
def label(t):
    b = re.sub(r'(-A3|-ko|-a|_full|_coll|_dlc\d)+$', '', t)
    if re.search(r'(-bk|_bk|_44)(_dlc\d)?$', t) and t not in rules: return 'silhouette'
    return rules.get(t) or rules.get(b) or next((v for k, v in rules.items() if k.endswith('*') and t.startswith(k[:-1])), None)
for g in ('isle', 'maiden', 'beasts'):
    gone = set(re.findall(r"'([^']+)'", (R / 're' / g / 'land.log').read_text('utf-8').split('missing:')[1]))
    rows = [l.split('\t') for l in (R / 're' / g / 'cards.tsv').read_text('utf-8').split('\n')[1:] if l]
    un = {r[6].split('@')[0] for r in rows if r[1] in ('5', '105') and not r[3].strip() and 'dummy' not in r[6]} - {'', 'ca_card_reverse'}
    un |= {r[6].split('@')[0] for r in rows if '_card_chara-' in r[6] and not r[3].strip() and 'dummy' not in r[6]}; gone |= set(re.findall(r"'([^']+)'", (R / 're' / g / 'chara.log').read_text('utf-8').split('missing:')[1]))  # portraits
    miss = sorted(t for t in un if not label(t)); real = [t for t in miss if t not in gone]; bad += len(real)
    print(f'{g}: {len(un)} pictures, {len(un) - len(miss)} labelled, {len(miss) - len(real)} not shipped with the game, {len(real)} WITHOUT LABEL {real}')
keys = {'terrain.' + v for v in rules.values()}; lost = sorted(keys - words.keys()); spare = sorted(k for k in words if k.startswith('terrain.') and k not in keys)
print('labels without words:', lost or 'none', '| words without picture:', spare or 'none'); sys.exit(bool(bad or lost))
