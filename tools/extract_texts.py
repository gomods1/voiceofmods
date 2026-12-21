"""extract_texts.py [game...] : the games' own words in all six languages, side by side: re/<game>/words.tsv (table, key, en, es, fr, de, it, jp).
For translating the mod with the vocabulary of the games. Game data: for looking at only, never commit it."""
import sys; sys.stdout.reconfigure(encoding='utf-8')
import csv, io, pathlib
root = pathlib.Path(__file__).resolve().parents[1]; sys.path.insert(0, str(root / 'tools/playtest')); import voc, UnityPy
LANGS = ['en', 'es', 'fr', 'de', 'it', 'jp']
def table(raw):
    return {p[0]: ' '.join(p[1].split()) for p in csv.reader(io.StringIO(raw, newline='')) if len(p) > 1 and p[0]}
for g in [a for a in sys.argv[1:] if a in voc.FOLDER] or list(voc.FOLDER):
    data = next(pathlib.Path(voc.STEAM, voc.FOLDER[g]).glob('*_Data')); all_ = {}
    for lang in LANGS:
        f = next((x for x in (data / 'StreamingAssets').rglob(f'asset_text_{lang}') if x.is_file()), None)
        if f is None: print(g, 'no texts for', lang); continue
        for o in UnityPy.load(str(f)).objects:
            if o.type.name == 'TextAsset':
                d = o.read(); s = d.m_Script; s = s if isinstance(s, str) else s.decode('utf-8', 'replace')
                (root / f're/{g}/text').mkdir(parents=True, exist_ok=True); (root / f're/{g}/text/{d.m_Name}_{lang}.txt').write_text(s, encoding='utf-8', errors='replace', newline='')
                for k, v in table(s).items(): all_.setdefault((d.m_Name, k), {})[lang] = v
    with open(root / f're/{g}/words.tsv', 'w', encoding='utf-8', newline='\n', errors='replace') as o:
        for (t, k), v in all_.items(): o.write('\t'.join([t, k, *(v.get(l, '') for l in LANGS)]) + '\n')
    print(g, len(all_), 'texts')
