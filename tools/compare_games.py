"""Compare the Cpp2IL 'diffable-cs' dumps of the three games.
Usage: python -I compare_games.py <re dir> [TypeName ...]   (with names: print a member diff)
"""
import sys, re, pathlib, collections
root = pathlib.Path(sys.argv[1]); games = ['isle', 'maiden', 'beasts']
noise = re.compile(r'\s*//.*$|\[(?:Address|Token|FieldOffset|CallAnalysis|CalledBy|Calls|CallerCount|Cpp2IlInjected)[^\]]*\]')
def load(g):
    base = root/g/'cs'/'DiffableCs'/'Assembly-CSharp'; out = {}
    for f in base.rglob('*.cs'):
        lines = []
        for l in f.read_text('utf-8', 'replace').splitlines():
            l = noise.sub('', l).strip()
            if l and not l.startswith('[') : lines.append(l)
        out[f.relative_to(base).as_posix()] = lines
    return out
D = {g: load(g) for g in games}
if len(sys.argv) > 2:
    for n in sys.argv[2:]:
        for k in sorted(set().union(*D.values())):
            if k.rsplit('/',1)[-1] != n + '.cs': continue
            sets = {g: set(D[g].get(k, [])) for g in games}
            print('==', k, {g: len(D[g].get(k, [])) for g in games})
            for l in sorted(set().union(*sets.values())):
                have = [g for g in games if l in sets[g]]
                if len(have) < 3: print('  ', ','.join(have).ljust(14), l)
    sys.exit()
keys = set().union(*D.values())
inall = [k for k in keys if all(k in D[g] for g in games)]
same = [k for k in inall if D['isle'][k] == D['maiden'][k] == D['beasts'][k]]
mb = [k for k in inall if D['maiden'][k] == D['beasts'][k]]
print({g: len(D[g]) for g in games}, 'in all', len(inall), 'identical in all', len(same), 'maiden==beasts', len(mb))
for combo in (['isle'], ['maiden'], ['beasts'], ['isle','maiden'], ['maiden','beasts'], ['isle','beasts']):
    ks = sorted(k for k in keys if [g for g in games if k in D[g]] == combo)
    print('\n## only in', combo, len(ks))
    c = collections.Counter(k.rsplit('/',1)[0] if '/' in k else '.' for k in ks)
    print('  dirs:', c.most_common(12)); print('  ', ' '.join(k.rsplit('/',1)[-1][:-3] for k in ks)[:3500])
print('\n## differing, by size of change')
diff = sorted(((len(set(D['isle'][k])^set(D['maiden'][k]))+len(set(D['maiden'][k])^set(D['beasts'][k])), k) for k in inall if k not in set(same)), reverse=True)
print(' '.join(f"{k.rsplit('/',1)[-1][:-3]}({n})" for n,k in diff)[:9000])
