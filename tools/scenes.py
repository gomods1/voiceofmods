"""scenes.py: what the story scenes of the three games show, counted from every event of every map (re/<game>/events.tsv, written by the test
command "events", and cards.tsv). Prints per game the pictures on story cards by kind and how many have words in src/Game/terrain.txt.
scenes.py missing [game]: the pictures without words, most used first.   scenes.py show game map event: one scene as a list."""
import sys; sys.stdout.reconfigure(encoding='utf-8'); import collections, pathlib, re
root = pathlib.Path(__file__).resolve().parents[1]; GAMES = ('isle', 'maiden', 'beasts')
def rows(g, name): return [l.split('\t') for l in (root / 're' / g / name).read_text('utf-8').split('\n')[1:] if l]
def cards(g): return {r[0]: (r[6].split('@')[0].strip(), r[3], r[4], r[8].split('@')[0].strip()) for r in rows(g, 'cards.tsv') if len(r) > 8}
def value(x, k): m = re.search(rf'\b{k}=("[^"]*"|\S+)', x); return m[1].strip('"') if m else None
def card(x):
    """The card number of a story card; None when a game variable decides it."""
    m = re.search(r'cardIDParam=\{([^}]*)\}', x)
    return None if not m or 'paramType' in m[1] else value(m[1], 'paramValue') or '0'  # card 0 is the plain text card
words = {}; families = []
for l in (root / 'src/Game/terrain.txt').read_text('utf-8').split('\n'):
    kv = l.split(' = ')
    if len(kv) == 2 and not l.startswith('#'): (families.append((kv[0][:-1], kv[1])) if kv[0].endswith('*') else words.__setitem__(kv[0], kv[1]))
def known(p):
    k = words.get(p) or words.get(re.sub(r'(-A3|-ko|-a|_full|_coll|_dlc\d)+$', '', p)) or next((v for s, v in families if p.startswith(s)), None)
    return k or ('silhouette' if re.search(r'(-bk|_bk|_44)(_dlc\d)?$', p) else None)
def kind(p): p = re.sub(r'^ca-\d+_img_card_|^ca-\d+_', '', p); return re.sub(r'[-_]?\d.*$', '', p) or p
if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['show']:
        c = cards(a[1])
        for r in rows(a[1], 'events.tsv'):
            if r[0].endswith('map' + a[2]) and r[2] == a[3] and r[6] in ('3DImage', '3DImageAnim', '3DGroupImageAnim', 'EffectPlay', 'CameraShake', 'TouchWait', 'Choices', 'Switch', 'Label', 'Jump', 'GroupDelete', 'MoviePlay', 'Battle', 'Fade'):
                i = card(r[7]); print(r[4], r[5], r[6], (c.get(i, ('',))[0:2] if r[6] == '3DImage' and i else ''), r[7][:170])
        sys.exit()
    for g in GAMES if len(a) < 2 else a[1:]:
        c = cards(g); use = collections.Counter(); text = collections.Counter(); keys = collections.Counter()
        for r in rows(g, 'events.tsv'):
            if r[6] != '3DImage': continue
            keys.update(re.findall(r'(\w+)=', r[7])); i = card(r[7])
            p = c[i][0] or '(card without a picture)' if i in c else '(decided by a variable)' if i is None else f'(no such card {i})'; use[p] += 1
            if value(r[7], 'messageID') or value(r[7], 'titleID') or i in c and (c[i][1] or c[i][2]): text[p] += 1
        if a[:1] == ['missing']:
            for p, n in use.most_common():
                if p.startswith('ca') and not known(p): print(g, n, text[p], p)
            continue
        print(f'== {g}: {sum(use.values())} story cards, {len(use)} pictures; fields {keys.most_common(24)}')
        k = collections.defaultdict(lambda: [0, 0, 0, 0])
        for p, n in use.items(): x = k[kind(p)]; x[0] += 1; x[1] += n; x[2] += text[p]; x[3] += bool(known(p))
        for q, (pics, n, t, w) in sorted(k.items(), key=lambda x: -x[1][1])[:30]: print(f'   {q:28} {pics:4} pictures, shown {n:5} times, {t:5} with text of the scene, {w:4} have words')
