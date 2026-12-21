"""Show a type from the dumps with addresses and field offsets resolved to names.
python -I tools/show.py <game> sig <Type>...            member signatures
python -I tools/show.py <game> body <Type> [Method]     resolved method bodies
python -I tools/show.py <game> callers <Type.Method>    who calls it
"""
import sys,re,pathlib,json; sys.stdout.reconfigure(encoding="utf-8")
root=pathlib.Path(__file__).resolve().parent.parent/'re'; g,mode=sys.argv[1:3]; cs=root/g/'cs/DiffableCs'
def db():
    c=root/g/'symbols.json'
    if c.exists(): return json.loads(c.read_text('utf-8'))
    addr={}; fields={}; bases={}
    for f in cs.rglob('*.cs'):
        stack=[]; pend=None; depth=0
        for l in f.read_text('utf-8','replace').splitlines():
            s=l.strip(); ind=len(l)-len(l.lstrip('\t'))
            m=re.match(r'(?:(?:public|private|internal|protected|sealed|static|abstract|readonly|new)\s+)*(class|struct|interface|enum)\s+(\S+)(?:\s*:\s*(.*))?$',re.sub(r'\s*//.*$','',s))
            if m:
                stack=stack[:ind]; stack+=['?']*(ind-len(stack)); stack.append(m[2]); n='.'.join(stack)
                if m[3]: bases[n]=m[3].split(',')[0].strip().split('.')[-1]
                continue
            t='.'.join(stack[:max(ind,1)])
            m=re.search(r'Field offset: 0x([0-9A-Fa-f]+)',s)
            if m:
                h=re.sub(r'\s*//.*$','',s).rstrip(';').split('=')[0].split()
                if h and 'const' not in h and 'static' not in h: fields.setdefault(t,{})[str(int(m[1],16))]=h[-1]+':'+h[-2] if len(h)>1 else h[-1]
            m=re.match(r'\[Address\(RVA = "0x([0-9A-Fa-f]+)"',s)
            if m: pend=int(m[1],16); continue
            if s.startswith('[') or not s: continue
            if pend is not None:
                h=re.sub(r'\s*//.*$','',s); n=re.search(r'([\w<>|.`,]+)\(',h)
                if n: addr.setdefault('%x'%(0x180000000+pend),[]).append(t+'.'+n[1])
                pend=None
    d={'addr':addr,'fields':fields,'bases':bases}; c.write_text(json.dumps(d),'utf-8'); return d
if mode=='sig':
    b=cs/'Assembly-CSharp'
    for n in sys.argv[3:]:
        for f in sorted(b.rglob(n+'.cs')):
            print('#####',f.relative_to(b).as_posix()); skip=re.compile(r'^\s*(\[.*\]|\{ \}|\{|\})?\s*$'); hide=None
            for l in f.read_text('utf-8','replace').splitlines():
                l=re.sub(r'\s*//.*$','',l); ind=len(l)-len(l.lstrip('\t'))
                if hide is not None:
                    if l.strip()=='}' and ind==hide: hide=None
                    continue
                if re.search(r'(class|struct) <',l) : hide=ind; continue
                if skip.match(l) or l.strip() in('get { }','set { }','private get { }','private set { }') or 'RVA =' in l or re.search(r'\b[gs]et_\w+\(|__BackingField|^\s+(private|internal) (static )?\S+ <',l): continue
                print(l[:190].replace('\t',' '))
    sys.exit()
D=db(); isil=root/g/'isil/IsilDump/Assembly-CSharp'
def name(a):
    n=D['addr'].get(a.lower().removeprefix('0x')); 
    return a if not n else (n[0] if len(n)==1 else n[0]+' (+%d same body)'%(len(n)-1))
def allfields(t):
    out={}; seen=set()
    while t and t not in seen:
        seen.add(t); 
        for k,v in D['fields'].get(t,{}).items(): out.setdefault(k,v)
        t=D['bases'].get(t)
    return out
if mode=='body':
    want=sys.argv[4].lower() if len(sys.argv)>4 else ''
    for f in isil.rglob(sys.argv[3]+'.txt'):
        t=f.read_text('utf-8','replace'); ty=re.search(r'Type: (\S+)',t); ty=ty[1].split('.')[-1] if ty else sys.argv[3]
        fl=allfields(ty.replace('/','.').replace('+','.'))
        for p in re.split(r'(?m)^(?=Method: )',t)[1:]:
            h=p.split('\n',1)[0]
            if want not in h.lower(): continue
            i=p.find('ISIL:'); print('###',h); this={'rcx'}; out=[]
            for l in p[i+5:].splitlines():
                l=l.strip()
                if not l: continue
                m=re.match(r'\d+ Move (\w+), (\w+)$',l)
                if m and m[2] in this: this.add(m[1])
                elif (m:=re.match(r'\d+ (?:Move|LoadAddress|Add|Subtract|Xor) (\w+),',l)) and m[1] in this and m[1]!='rcx': this.discard(m[1])
                l=re.sub(r'0x18[0-9A-Fa-f]{7}',lambda m:name(m[0]),l)
                def fld(m): return 'this.'+fl[m[2]].split(':')[0] if m[1] in this and m[2] in fl else m[0]
                l=re.sub(r'\[(\w+)\+(\d+)\]',fld,l)
                if re.search(r'il2cpp_codegen_init|Push|Pop|ShiftStack|\[rsp|\[rbp',l): continue
                if re.search(r'Call|Return|Jump|Compare|"|this\.|Move r?[cd89]\w+, \d+$',l): out.append(l)
            print('\n'.join('  '+c[:230] for c in out[:260]))
elif mode=='callers':
    keys=[a for a,n in D['addr'].items() if any(x.endswith(sys.argv[3]) for x in n)]; print(keys)
    if not keys: sys.exit('no such method; a constructor is written Class.Class')
    # the disassembly writes "call 00000001803744D0h", the ISIL writes the resolved name or 0x1803744D0
    pat=re.compile('|'.join('(?:call|jmp) 0*%s'%k for k in keys),re.I); ty=sys.argv[3].split('.')[0]
    for f in isil.rglob('*.txt'):
        t=f.read_text('utf-8','replace')
        if not pat.search(t): continue
        for p in re.split(r'(?m)^(?=Method: )',t)[1:]:
            if pat.search(p): print('  ',f.stem,'::',p.split('\n',1)[0][8:][:120])
