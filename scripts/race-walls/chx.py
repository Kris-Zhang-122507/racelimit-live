# every chicane: our barriers against the measured ground, barriers and the mapped tarmac
import json,sys,glob,os; sys.path.insert(0,'/home/claude/walls')
from gen import *
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
def turns(P):
    N=len(P); D=np.roll(P,-5,0)-np.roll(P,5,0); h=np.unwrap(np.arctan2(D[:,1],D[:,0])); k=np.gradient(h); k=np.convolve(np.r_[k[-6:],k,k[:6]],np.ones(13)/13,'valid'); o=[]; i=0
    while i<N:
        if abs(k[i])<.0055: i+=1; continue
        s=np.sign(k[i]); e=i
        while e<N and np.sign(k[e])==s and abs(k[e])>=.0055: e+=1
        a=np.degrees(k[i:e].sum())
        if abs(a)>14: o.append([i,e,a])
        i=e+1
    return o
def chic(P):
    t=turns(P); N=len(P); o=[]
    for a,b in zip(t,t[1:]+[[t[0][0]+N,t[0][1]+N,t[0][2]]]):
        if a[2]*b[2]<0 and b[0]-a[1]<75 and min(abs(a[2]),abs(b[2]))>24 and abs(a[2]+b[2])<85: o.append((a[0],b[1],round(a[2]),round(b[2])))
    return o
def draw(ax,s,i0,i1,dt):
    d,P,g,C,L,Rr,mm=dt; N=len(P); M=len(C); j=json.load(open(W+s+'.json')); idx=np.arange(i0,i1)%N; v=P[idx[-1]]-P[idx[0]]; a=np.arctan2(v[1],v[0]); R2=np.array([[np.cos(a),np.sin(a)],[-np.sin(a),np.cos(a)]]); O=P[idx[len(idx)//2]]; r=lambda q:(np.asarray(q,float)-O)@R2.T
    T=np.roll(P,-1,0)-np.roll(P,1,0); T/=np.hypot(*T.T)[:,None]; Lx=np.c_[T[:,1],-T[:,0]]; h=d['half']; ax.set_facecolor('#dfe8d2')
    U=(L-Rr); U/=np.hypot(*U.T)[:,None]; m0=int(mm[idx[0]]); m1=int(mm[idx[-1]]); m1+= M if m1<m0 else 0; G=g['length']
    for q in g['runoff']:
        for sh in (0,G):
            A=max(q[1]+sh,m0-10); B=min(q[2]+sh,m1+10)
            if B<=A or (len(q)>8 and q[8]): continue
            ks=np.arange(A,B+.5,1); e=[at(q,min(max(k-sh,q[1]),q[2]-.01),G) for k in ks]
            if any(x is None for x in e): continue
            e=np.array(e); jj=(np.round(ks).astype(int))%M; E,sg=(L,1) if q[0]=='L' else (Rr,-1); pi=E[jj]+U[jj]*sg*e[:,:1]; po=E[jj]+U[jj]*sg*e[:,1:]
            c=q[5]; c={'gravel':'#d9c79a','grass':'#b9d3a0','sand':'#e3d6b0'}.get(c,NAMED.get(c,c))
            try: ax.fill(*r(np.r_[pi,po[::-1]]).T,color=c,alpha=.55,lw=0)
            except Exception: pass
    for S,E,sg in (('L',L,1),('R',Rr,-1)):
        x=np.array([q[0] for q in g['walls'][S]],float); y=np.array([0 if q[1] is None else q[1] for q in g['walls'][S]],float); nn=[q[2]=='none' for q in g['walls'][S]]; ks=np.arange(m0,m1); wd=np.interp(ks%G,x,y); no=np.array([nn[max(0,np.searchsorted(x,k%G,'right')-1)] for k in ks]); q=r(E[ks%M]+U[ks%M]*sg*wd[:,None]); ax.scatter(*q[~no].T,s=9,c='k',zorder=5); ax.scatter(*q[no].T,s=4,c='orange',zorder=5)
    for p in j.get('roads',[]):
        p=p.get('p') if isinstance(p,dict) else p
        try: ax.plot(*r(np.array(p,float)[:,:2]).T,color='#999',lw=1,ls=':')
        except Exception: pass
    for p in j.get('race',[]): ax.plot(*r(np.array(p,float)[:,:2]).T,'c-',lw=2)
    for p in (P+Lx*h,P-Lx*h): ax.plot(*r(p[idx]).T,'k',lw=1.6)
    ax.plot(*r((P+Lx*np.array(d['wallL'])[:,None])[idx]).T,'b',lw=1.8); ax.plot(*r((P-Lx*np.array(d['wallR'])[:,None])[idx]).T,'r',lw=1.8)
    for k in range(0,len(idx),20): ax.text(*r(P[idx[k]]),str(idx[k]),fontsize=7)
    q=r(P[idx]); ax.set_xlim(q[:,0].min()-10,q[:,0].max()+10); ax.set_ylim(q[:,1].min()-48,q[:,1].max()+48); ax.set_aspect('equal'); ax.set_title(f'{s} {i0}-{i1}',fontsize=11)
if __name__=='__main__':
    if sys.argv[1]=='list':
        for s in sorted(MAP):
            f=f'{R}{s}/{s}.track.json'
            if os.path.exists(f): d=json.load(open(f)); P=np.c_[d['x'],d['z']]; print(s,len(P),chic(P))
    else: # slug:a-b,...
        jobs=[]; 
        for a in sys.argv[2:]:
            s,q=a.split(':'); dt=warp(s); jobs+=[(s,*map(int,z.split('-')),dt) for z in q.split(',')]
        n=len(jobs); c=2; f,ax=plt.subplots((n+1)//2,c,figsize=(22,8*((n+1)//2)),squeeze=False)
        for x,(s,a,b,dt) in zip(ax.flat,jobs): draw(x,s,a,b,dt)
        plt.tight_layout(); plt.savefig(sys.argv[1],dpi=62)
