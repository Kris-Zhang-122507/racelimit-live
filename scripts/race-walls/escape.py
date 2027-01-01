# Escape roads at chicanes: what's put in by hand (the key "hand" in public/data/race-world/<slug>.json), where the barrier doesn't run
# along the road but behind a road of its own. From the map (the old straight at Monza, Suzuka's escape road), the measured ground, a
# satellite picture of Monza's first chicane, and the FIA race directors' notes (rows of foam blocks at Monza; stay right and rejoin at the
# far end at Monza's second; the small road beside Mexico's turn 4; tarmac at Montreal's turn 9).
# Places are in metres along and across the stretch of track named (way of travel +x), as chx.py plots them. python3 escape.py
import json,numpy as np,os
H=os.path.dirname(os.path.abspath(__file__)); U=H+'/../../unity/com.racelimit.game/Tracks/'; W=H+'/../../public/data/race-world/'
class F:
    def __init__(s,slug,i0,i1):
        d=json.load(open(f'{U}{slug}/{slug}.track.json')); s.P=P=np.c_[d['x'],d['z']]; s.N=len(P); s.h=d['half']; idx=np.arange(i0,i1)%s.N; v=P[idx[-1]]-P[idx[0]]; a=np.arctan2(v[1],v[0]); s.R=np.array([[np.cos(a),np.sin(a)],[-np.sin(a),np.cos(a)]]); s.O=P[idx[len(idx)//2]]
        T=np.roll(P,-1,0)-np.roll(P,1,0); T/=np.hypot(*T.T)[:,None]; s.L=np.c_[T[:,1],-T[:,0]]
    def w(s,q): return [[round(float(a),2),round(float(b),2)] for a,b in np.asarray(q,float)@s.R+s.O]
    def edge(s,i0,i1,off,step=3): # the line off metres out from the road's edge (+ = its left), sample i0 to i1
        g=np.sign(off); off=abs(off) if abs(off)>.01 else 0; ii=np.r_[np.arange(i0,i1,step if i1>i0 else -step),i1]; return [[round(float(a),2),round(float(b),2)] for a,b in s.P[ii%s.N]+s.L[ii%s.N]*(g*(s.h+off))[...,None]]
def put(slug,**k):
    f=W+slug+'.json'; j=json.load(open(f)); j.setdefault('hand',{}).update(k); raw=json.dumps(j,separators=(',',':'),ensure_ascii=False); open(f,'w').write(raw+('\n' if open(f).read().endswith('\n') else ''))

# ---- Monza, turns 1 and 2: the old straight carries on, four rows of blocks across it, and joins the track again further up ----
f=F('monza',830,1130); w=f.w; yr,yl=-24.4,-36.0 # (its right and left edge)
mouth=f.edge(872,903,.62,2)
old=dict(l=w([(-82,yl),(-60,yl),(0,yl),(60,yl),(104,yl)]),r=[*f.edge(880,901,.6,3),*w([(-52,yr),(0,yr),(46,yr-.3)]),*f.edge(1040,1085,.6,5)],c='road')
tri=dict(l=f.edge(900,948,.6,2),r=w([(-57.5,yr-.2),(-45,-13.9),(-28.6,.4)]),c='road')
green=dict(l=f.edge(868,902,.62,2),r=[f.edge(i,i+1,1.5+2.1*min(1,max(0,(i-872)/16))**1.5,1)[0] for i in range(868,903,2)],c='#3cae74')
apex=dict(l=f.edge(912,937,1.9,2),r=w([(-50.5,-14.5),(-43.5,-9.5),(-37.5,-3.5),(-36.5,-1)]),c='#3cae74')
rows=[]
for n,x in enumerate((-34,-12,10,32)): rows.append(w([(x,yl+.3),(x,yl+6.9)] if n%2==0 else [(x,yr-.3),(x,yr-6.9)]))
put('monza',open=[dict(k=0,ground='grass',p=w([(-100,-40),(-80,-41.5),(-50,-44),(0,-44.5),(50,-44),(85,-42.5),(118,-41)]),areas=[old,tri,green,apex],
  lines=[[w([(-66,yl+.25),(-30,yl+.25),(30,yl+.25),(88,yl+.25)]),.16,.045],[w([(-49.5,yr-.25),(-10,yr-.25),(44,yr-.3)]),.16,.045]],
  bands=[dict(p=w([(-57.2,yr),(-45,-13.5),(-28.8,.9)]),w=1.1,c='rwg',L=1.4,h=.05,lift=.03)],foam=rows)])

# ---- Monza, turns 4 and 5: straight on is a wide tarmac run-off on the right that narrows past turn 5 and joins the track beyond it ----
g=F('monza',2030,2300); w=g.w
def R(a,b,off,st=3): return g.edge(a,b,-off,st)
tar=dict(l=R(2096,2246,.6),r=w([(-60,40),(-46,45),(-33,48.2),(-17,46.5),(-2,39),(10,30),(20,24.5),(34,21.8),(55,21.3),(74,20.2),(86,17.6)]),c='run')
gr=dict(l=R(2098,2232,.62),r=R(2098,2232,2.2),c='#8fb878')
o2=json.load(open(W+'monza.json'))['hand']['open']
put('monza',open=[*o2,dict(k=1,ground='grass',p=w([(-95,31.5),(-64,43),(-48,49.5),(-30,52.5),(-12,50.5),(4,42),(18,34.5),(40,29.5),(62,26),(90,22.6)]),areas=[tar,gr],
  bands=[dict(p=R(2143,2203,3.4,4),w=.3,c='yellow',lift=.05)],foam=[[R(2139,2141,3.0,2)[0],R(2139,2141,4.1,2)[0]]])])

# ---- Suzuka, the last chicane: an escape road straight on, round behind the gravel and back to the track after the chicane ----
f=F('suzuka',5300,5570); w=f.w
mid=np.array([(-66,-31.5),(-55,-35),(-40,-38.4),(-20,-40.6),(-8,-40.8),(-3.2,-38.6),(-1.2,-34),(-.2,-26),(1.2,-19),(5,-13.6),(11,-10.6),(18,-11.5)]); D=np.gradient(mid,axis=0); D/=np.hypot(*D.T)[:,None]; n=np.c_[-D[:,1],D[:,0]]; wd=np.array([5,4.4,3.8,3.6,3.6,3.6,3.6,3.5,3.5,3.6,4,4.4])[:,None]
road=dict(l=w(mid+n*wd),r=w(mid-n*wd),c='road')
side=dict(l=f.edge(5352,5425,.6),r=f.edge(5352,5425,8.5),c='run')
grn=dict(l=f.edge(5352,5416,8.5),r=f.edge(5352,5416,11),c='#72c497')
gv=dict(l=f.edge(5428,5494,.6),r=[*w([(-9,-16)]),*f.edge(5438,5494,11)],c='gravel')
put('suzuka',open=[dict(k=0,ground='grass',p=w([(-82,-46.5),(-60,-48),(-30,-49),(0,-49.5),(25,-48.5),(50,-46),(66,-45.6)]),areas=[gv,side,grn,road])])

put('montreal',surf=[[0,1946,136,1,2]])                                             # turns 8 and 9: tarmac, the gravel's gone
put('mexico-city',surf=[[1,2033,30,0,8.6],[1,2063,12,0,8],[1,2075,10,0,6],[1,2085,10,0,4]],noPaint=[[1,2040,2070]]) # turn 4: the small road beside the track
