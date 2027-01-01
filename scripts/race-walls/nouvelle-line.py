import json,sys; sys.path.insert(0,'/home/claude/walls')
import numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from PIL import Image, ImageOps
fr=json.load(open('nc_fr.json')); O=np.array(fr['O']);R2=np.array(fr['R2']); r=lambda q:(np.asarray(q,float)-O)@R2.T; inv=lambda q:np.asarray(q,float)@R2+O
im=np.array(ImageOps.exif_transpose(Image.open('/mnt/user-data/uploads/d1f550dc-image.jpg')).convert('RGB')); print(im.shape)
K=17.9*im.shape[1]/1206; X=lambda px:-17-(px*1206/im.shape[1]-890)/17.9; Y=lambda py:-1.5-(py*1206/im.shape[1]-465)/17.9
w=json.load(open('/home/claude/racelimit-live/public/data/race-world/monte-carlo.json'))
# the new centre line: straight in, square left, flat, 45 degrees out
def fillet(P,R):
    out=[P[0]]
    for a,b,c,rr in zip(P[:-2],P[1:-1],P[2:],R):
        a,b,c=map(np.array,(a,b,c)); u=(a-b)/np.hypot(*(a-b)); v=(c-b)/np.hypot(*(c-b)); th=np.arccos(np.clip(u@v,-1,1)); t=rr/np.tan(th/2); p,q=b+u*t,b+v*t; m=(u+v)/np.hypot(*(u+v)); ce=b+m*rr/np.sin(th/2); a0=np.arctan2(*(p-ce)[::-1]); a1=np.arctan2(*(q-ce)[::-1]); d=(a1-a0+np.pi)%(2*np.pi)-np.pi; out+=[tuple(ce+rr*np.array([np.cos(a0+d*f),np.sin(a0+d*f)])) for f in np.linspace(0,1,16)]
    return np.array(out+[P[-1]])
old=json.load(open('/tmp/mc_old.json')) if 0 else None
import subprocess
o=json.loads(subprocess.run(['git','-C','/home/claude/racelimit-live','show','d89f9cd:unity/com.racelimit.game/Tracks/monte-carlo/monte-carlo.track.json'],capture_output=True).stdout); P0=np.c_[o['x'],o['z']]; q=r(P0); i0=1960+int(np.abs(q[1960:2040,0]+70).argmin()); i1=2100+int(np.abs(q[2100:2260,0]-74).argmin())
R1=float(sys.argv[1]) if len(sys.argv)>1 else 8
C=[tuple(q[i0]),(-7.5,21.0),(-7.5,0.0),(17.2,0.0),(29.6,11.4),tuple(q[i1])]; L=fillet(C,[R1,R1,14,18]); s=np.r_[0,np.cumsum(np.hypot(*np.diff(L,axis=0).T))]; n=i1-i0; t=np.linspace(0,s[-1],n+1); W=np.c_[np.interp(t,s,L[:,0]),np.interp(t,s,L[:,1])]
for _ in range(2): W[1:-1]=(W[:-2]+2*W[1:-1]+W[2:])/4
print(i0,i1,'len',s[-1],'n',n); json.dump(dict(i0=i0,i1=i1,W=inv(W).tolist()),open('nc_line.json','w'))
T=np.gradient(W,axis=0); T/=np.hypot(*T.T)[:,None]; N=np.c_[-T[:,1],T[:,0]]
f,a=plt.subplots(figsize=(20,12)); a.imshow(im,extent=[X(0),X(im.shape[1]),Y(im.shape[0]),Y(0)]); a.plot(*W.T,'r'); 
for sg in (1,-1): a.plot(*(W+N*4.6*sg).T,'b',lw=2)
for ln in w['race']:
    p=ln.get('p') if isinstance(ln,dict) else ln; a.plot(*r(np.array(p,float)[:,:2]).T,'c.-')
for b in w['buildings']:
    p=np.array(b['p']); z=r(np.r_[p,p[:1]]); a.plot(*z.T,'m')
S=w['sea']; pts=[]
print({k:v for k,v in S.items() if k!='rows'})
for iz,x0,nn in S['rows']:
    for u in range(x0,x0+nn): pts.append((S['x0']+(u+.5)*S['cell'],S['z0']+(iz+.5)*S['cell']))
z=r(np.array(pts)); k=(np.abs(z[:,0])<45)&(np.abs(z[:,1])<30); a.plot(*z[k].T,'w.',ms=3)
H=json.load(open('nc_hand.json')) if len(sys.argv)>2 else {}
for c,v in H.items(): a.plot(*np.array(v).T,c)
a.set_xlim(45,-38); a.set_ylim(-20,32); a.set_aspect('equal'); a.set_xticks(range(-35,46,5)); a.set_yticks(range(-20,33,4)); a.grid(alpha=.25); plt.tight_layout(); plt.savefig('sat.png',dpi=62)
