from fit import *
def head(P,n,k=4): D=np.roll(P,-k,0)-np.roll(P,k,0); return np.arctan2(D[:,0],D[:,1])
def warp(slug):
    d,P,g,L,Rr=load(slug); C=(L+Rr)/2; m,Q,t,dist,e=fit(P,C); C=(C*[1,m])@Q+t; L=(L*[1,m])@Q+t; Rr=(Rr*[1,m])@Q+t
    N=len(P); M=len(C); T=cKDTree(C); 
    # start: the nearest of theirs to our sample 0
    j0=int(T.query(P[0])[1]); C2=np.roll(C,-j0,0); hp=head(P,N); hc=head(C2,M); st=1; K=45 # a band of +-K samples about the diagonal
    W=2*K+1; big=1e18; cost=np.full((N+1,W),big); back=np.zeros((N+1,W),np.int8)
    cen=lambda i:int(round(i*M/N))
    # curvature too: the shape counts, not only the place
    def curv(h,k=6): q=np.roll(h,-k)-np.roll(h,k); return (q+np.pi)%(2*np.pi)-np.pi
    kp,kc=curv(hp),curv(hc)
    def c(i,js):
        a=(hc[js%M]-hp[i%N]+np.pi)%(2*np.pi)-np.pi; pd=np.hypot(*(C2[js%M]-P[i%N]).T); return 14*np.abs(a)+18*np.abs(kc[js%M]-kp[i%N])+0.012*pd
    js=np.arange(-K,K+1); cost[0]=c(0,js)+0.02*np.abs(js)
    for i in range(1,N+1):
        jj=cen(i)+js; s=cen(i)-cen(i-1); cc=c(i,jj); pr=cost[i-1]
        # step 0,1,2 of theirs for one of ours (the diagonal is usual)
        opts=[]
        for step,pen in ((0,.03),(1,0),(2,.03)):
            sh=s-step; q=np.full(W,big); a=max(0,-sh); b=min(W,W-sh); q[a:b]=pr[a+sh:b+sh]; opts.append(q+pen)
        o=np.array(opts); k=o.argmin(0); cost[i]=o[k,np.arange(W)]+cc; back[i]=k
    e=int((cost[N]+0.02*np.abs(js)).argmin()); out=np.zeros(N+1,int)
    for i in range(N,-1,-1):
        out[i]=cen(i)+e-K
        if i: s=cen(i)-cen(i-1); e=e+s-int(back[i,e])
    mm=(out[:N]+j0).astype(float); k=np.ones(9)/9; mm=np.convolve(np.r_[mm[-4:]-M,mm,mm[:4]+M],k,'valid'); return d,P,g,C,L,Rr,mm%M
def sidewalls(g,M):
    o={}
    for s in 'LR':
        w=[r for r in g['walls'][s]]; x=np.array([r[0] for r in w],float); y=np.array([np.nan if (r[1] is None or r[2]=='none') else r[1] for r in w],float); o[s]=(x,y,w)
    return o
if __name__=='__main__' and 'warp' in sys.argv[0]:
    for s in sys.argv[1:]:
        d,P,g,C,L,Rr,mm=warp(s); M=len(C); j=np.round(mm).astype(int)%M; r=np.hypot(*(C[j]-P).T); print(s,'place residual med',round(float(np.median(r)),2),'p95',round(float(np.percentile(r,95)),2)); half=d['half']
        hp=head(P,0);hc=head(C,0); a=np.degrees(np.abs((hc[j]-hp+np.pi)%(2*np.pi)-np.pi)); print(' heading diff med',a.mean().round(2),'p95',np.percentile(a,95).round(1),'max',a.max().round(1))
        for c in d['corners']:
            i=c['i']; ks=np.arange(-30,71,10)+i; row=[]
            for S,o in (('L','wallL'),('R','wallR')):
                x,y,_=sidewalls(g,M)[S]; row.append(S+' ours '+' '.join(f"{d[o][k%len(P)]-half:4.1f}" for k in ks)+' | real '+' '.join(f"{np.interp(mm[k%len(P)],x,y):4.1f}" for k in ks))
            print(c['n'],c['name'],i,'~',int(mm[i])); print('   ',row[0]); print('   ',row[1])
