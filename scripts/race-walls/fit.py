import json,numpy as np,sys
from scipy.spatial import cKDTree
R='/home/claude/racelimit-live/unity/com.racelimit.game/Tracks/'; S='/home/claude/ext/tv/r/src/assets/cockpit/'
MAP={s:s for s in 'melbourne shanghai suzuka miami montreal catalunya spielberg silverstone hungaroring zandvoort monza madring baku austin mexico-city interlagos las-vegas lusail sakhir jeddah spa'.split()}; MAP.update({'monte-carlo':'monaco','singapore':'marina-bay','yas-marina-circuit':'yas-marina','spa-francorchamps':'spa'})
import os
def load(slug):
    d=json.load(open(f'{R}{slug}/{slug}.track.json')); P=np.c_[d['x'],d['z']]; g=json.load(open(f'{S}{MAP[slug]}.json')); E=np.array(g['edges'],float)/1000; L,Rr=E[:,[0,2]],E[:,[3,5]]; return d,P,g,L,Rr
def res(P,n): i=np.linspace(0,len(P),n,endpoint=False).astype(int); return P[i]
def fit(P,C):
    best=None; n=600; a=res(C,n); b=res(P,n)
    for m in (1,-1):
        A=a*[1,m]
        for sh in range(-24,25,2):
            B=np.roll(b,-sh,0); ca,cb=A.mean(0),B.mean(0); U,s,V=np.linalg.svd((A-ca).T@(B-cb)); Q=(U@V)
            if np.linalg.det(Q)<0: continue
            e=np.sqrt((((A-ca)@Q+cb-B)**2).sum(1).mean())
            if best is None or e<best[0]: best=(e,m,Q,cb-ca@Q)
    e,m,Q,t=best; 
    T=cKDTree(np.concatenate([P+(np.roll(P,-1,0)-P)*k/4 for k in range(4)])); D=T.data
    for it in range(60):
        A=C*[1,m]; W=A@Q+t; dist,ix=T.query(W); w=1/(1+(dist/1.0)**2); B=D[ix]; ca=(A*w[:,None]).sum(0)/w.sum(); cb=(B*w[:,None]).sum(0)/w.sum(); U,s,V=np.linalg.svd(((A-ca)*w[:,None]).T@(B-cb)); Q=U@V; t=cb-ca@Q
    W=(C*[1,m])@Q+t; dist,_=T.query(W); return m,Q,t,dist,e
if __name__=='__main__':
    for s in sorted(x for x in os.listdir(R) if os.path.isdir(R+x)):
        if s not in MAP: print(s,'no data'); continue
        d,P,g,L,Rr=load(s); m,Q,t,dist,e=fit(P,(L+Rr)/2); w=np.hypot(*(L-Rr).T)
        print(f"{s:20s} mir {m:2d} rms0 {e:6.1f} resid med {np.median(dist):.2f} p90 {np.percentile(dist,90):.2f} max {dist.max():.1f} | width med {np.median(w):.1f} p5 {np.percentile(w,5):.1f} p95 {np.percentile(w,95):.1f} ours {2*d['half']} | len {d['len']} {g['length']}")
