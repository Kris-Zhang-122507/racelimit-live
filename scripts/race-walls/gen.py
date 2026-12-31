# The real barriers and run-off, onto our own circuits: for every metre of lap, how far the barrier stands from the middle of
# the road on each side, and what lies in between. Measured data: github.com/linuz90/f1-telemetry-viewer (MIT, (c) 2025 linuz90),
# src/assets/cockpit/*.json. Their lap is matched to ours by the road's shape (warp.py), so the openings sit at our corners.
# python3 gen.py [slug ...]: writes the key "real" in public/data/race-world/<slug>.json. Our exported track.json gives the line.
from warp import *
W='/home/claude/racelimit-live/public/data/race-world/'
def at(r,m,M):
    a,b=r[1],r[2]
    if m<a:
        m+=M
    if not(a<=m<b): return None
    f=(m-a)/max(1e-6,b-a); u=r[3]; v=r[4]; ue=r[6] if len(r)>6 and r[6] is not None else u; ve=r[7] if len(r)>7 and r[7] is not None else v
    return u+(ue-u)*f, v+(ve-v)*f
def simplify(y,tol):
    keep=[0]; n=len(y); st=[(0,n-1)]; k={0,n-1}
    while st:
        a,b=st.pop()
        if b-a<2: continue
        x=np.arange(a,b+1); l=y[a]+(y[b]-y[a])*(x-a)/(b-a); e=np.abs(y[a:b+1]-l); i=int(e.argmax())
        if e[i]>tol: k.add(a+i); st+= [(a,a+i),(a+i,b)]
    return sorted(k)
# their names for the painted colours (their palette), and what counts as paint: a real colour or white, not grey asphalt; sand and
# dry grass are the ground itself
NAMED=dict(red='#c4262c',ice='#d5dade',berry='#8c1d48',yellow='#dba828',lemon='#ffd039',blue='#2c66b4',navy='#23407f',indigo='#3d2f86',wine='#6b2540',paint='#b23b40',green='#1f8d55',white='#dcdad2',kerb='#bf2c35',orange='#e88836',gold='#cdbd4c',pearl='#e2e2dd',ink='#202328',carbon='#2a2d32')
def rgb(c):
    c=NAMED.get(c,c) if isinstance(c,str) else None
    if not c or c[0]!='#': return None
    c=c[1:]; c=''.join(q*2 for q in c) if len(c)==3 else c; return tuple(int(c[i:i+2],16) for i in (0,2,4))
def area(g):
    o={}
    for r in g['runoff']: o[str(r[5])]=o.get(str(r[5]),0)+(r[2]-r[1])*abs((r[4] or 0)-(r[3] or 0))
    return o
def natural(c,A):
    if c in ('grass','sand'): return True
    q=rgb(c)
    if not q or c in NAMED: return False
    r,g,b=q; return r-b>=34 and g>b+20 and abs(r-g)<45 and A.get(c,0)>12000
def painted(c):
    q=rgb(c); return bool(q) and (max(q)-min(q)>=36 or min(q)>=175 or (min(q)>150 and max(q)-min(q)>=24))
def gen(s):
    d,P,g,C,L,Rr,mm=warp(s); N=len(P); M=g['length']; w=np.interp(mm,np.arange(len(C)),np.hypot(*(L-Rr).T))/2; out={'n':N}; A=area(g); cols=[]
    for S2 in 'LR':
        x,y,_=sidewalls(g,M)[S2]; y=np.array([0 if r[1] is None else r[1] for r in g['walls'][S2]],float); wd=np.interp(mm,x,y); q=w+wd
        rows=[r for r in g['runoff'] if r[0]==S2 and not(len(r)>8 and r[8]) and not natural(r[5],A)]; code=np.zeros(N,int); ap=np.ones(N)
        by=[[] for _ in range(M+2)]
        for r in rows:
            for k in range(int(r[1])-1,int(np.ceil(r[2]))+1): by[k%M].append(r)
        for i in range(N):
            iv=[]; gr=[]
            for r in by[int(mm[i])%M]:
                e=at(r,mm[i],M)
                if e is None or e[1]-e[0]<.05: continue
                (gr if r[5]=='gravel' else iv).append(e)
            t=0
            for u,v in sorted(iv):
                if u<=t+1.3: t=max(t,v)
            dd=wd[i]
            if gr and max(v for u,v in gr)-min(u for u,v in gr)>2: code[i]=2; ap[i]=max(.6,min(u for u,v in gr))
            elif t>.6*dd or dd-t<1.3: code[i]=1; ap[i]=min(2,dd)
            else: ap[i]=max(1,t)
        ks=simplify(q,.12); out[S2]=[[int(k),round(float(q[k]),2)] for k in ks]; rl=[]; i=0
        while i<N:
            e=i
            while e<N and code[e]==code[i] and abs(ap[e]-ap[i])<.6: e+=1
            rl.append([i,e-i,int(code[i]),round(float(ap[i:e].mean()),1)]); i=e
        out['s'+S2]=rl
        # the paint on the run-off: strips [from, how long, which colour, inner and outer edge at the start, and at the end], in metres
        # from the middle of the road
        PT=[]; a0=mm.copy(); un=np.unwrap(a0*2*np.pi/M)*M/2/np.pi
        for r in rows:
            if isinstance(r[5],str) and r[5]!='gravel' and painted(r[5]):
                for sh in (0,M,-M):
                    i0=int(np.searchsorted(un,r[1]+sh)); i1=int(np.searchsorted(un,r[2]+sh)); i1=min(i1,N-1)
                    if i1-i0<2 or i0>=N: continue
                    ea=at(r,min(max(un[i0]-sh,r[1]),r[2]-.01),M); eb=at(r,min(max(un[i1]-sh,r[1]),r[2]-.01),M)
                    if ea is None or eb is None or max(ea[1]-ea[0],eb[1]-eb[0])<.45: continue
                    q=rgb(r[5]); k=next((j for j,c in enumerate(cols) if sum(abs(a-b) for a,b in zip(c,q))<44),None)
                    if k is None: cols.append(q); k=len(cols)-1
                    PT.append([i0,i1-i0,k]+[round(float(v),1) for v in (w[i0]+ea[0],w[i0]+ea[1],w[i1]+eb[0],w[i1]+eb[1])])
        for q in PT: # (no slits between two pieces of the same colour)
            z=[r[0]-q[0] for r in PT if r is not q and r[2]==q[2] and 0<r[0]-(q[0]+q[1])<=2]
            if z: q[1]=min(z)
        out['p'+S2]=PT
        # the kerbs: where there's one at all (thin painted edges don't count), little gaps joined up, crumbs dropped
        K=np.zeros(M+1,bool)
        for r in g['kerbs']:
            wk=r[4] if len(r)>4 else None; wk=1 if wk is None else max(wk) if isinstance(wk,list) else wk
            if r[0]==S2 and wk>=.3 and not(len(r)>5 and r[5]==['white']):
                for k in range(int(round(r[1])),int(round(r[2]))): K[k%M]=1
        on=K[np.minimum(mm.astype(int),M-1)]; runs=[]; i=0
        while i<N:
            if on[i]:
                e=i
                while e<N and on[e]: e+=1
                if runs and i-(runs[-1][0]+runs[-1][1])<7: runs[-1][1]=e-runs[-1][0]
                else: runs.append([i,e-i])
                i=e
            else: i+=1
        out['k'+S2]=[r for r in runs if r[1]>=6]
    out['cols']=['%02x%02x%02x'%c for c in cols]
    p=W+s+'.json'; j=json.load(open(p)); j['real']=out; open(p,'w').write(json.dumps(j,separators=(',',':'),ensure_ascii=False)); c=lambda k:[sum(r[1] for r in out[k] if r[2]==q) for q in (0,1,2)]
    print(s,N,len(out['L']),len(out['R']),'grass/tarmac/gravel L',c('sL'),'R',c('sR'),os.path.getsize(p)//1024,'KB paint',len(out['pL'])+len(out['pR']),out['cols'],'kerb m L',sum(r[1] for r in out['kL']),'R',sum(r[1] for r in out['kR']))
for s in (sys.argv[1:] or sorted(MAP)):
    if os.path.isdir(R+s): gen(s)
