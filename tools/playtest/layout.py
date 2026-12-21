"""layout.py game map: draws a map from the game's data: "#" wall, "?" face down, "h" hidden, "." open, with the card numbers.
Run it in the project folder. Needs re/<game>/layouts.tsv: test command `layouts <folder of the raw maps>`."""
import sys,os,collections; sys.stdout.reconfigure(encoding='utf-8')
def load(g,m): return [l.split('\t') for l in open(f're/{g}/layouts.tsv',encoding='utf-8').read().split('\n')[1:] if l.split('\t')[0]==f'Pack1_map{m}']
def draw(g,m):
    M=load(g,m); xs=sorted({float(p[2]) for p in M}); ys=sorted({float(p[3]) for p in M})
    for y in ys: print(f'{y:5}',''.join(next((('#' if p[5]=='1' else 'h' if p[6]=='1' else '?' if p[4]=='1' else '.')+p[1].rjust(3) for p in M if float(p[2])==x and float(p[3])==y),'    ') for x in xs))
    print(len(M),collections.Counter(p[7] for p in M).most_common(12))
if __name__=='__main__': draw(*sys.argv[1:3])
