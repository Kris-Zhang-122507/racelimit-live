import json,numpy as np
p='/home/claude/racelimit-live/public/data/race-world/monte-carlo.json'; j=json.load(open(p)); ln=json.load(open('/tmp/skyt/nc_line.json')); fr=json.load(open('/tmp/skyt/nc_fr.json')); O=np.array(fr['O']);R2=np.array(fr['R2']); inv=lambda q:(np.asarray(q,float)@R2+O).round(2).tolist()
arc=lambda cx,cy,r,a0,a1,n=9:[(cx+r*np.cos(np.radians(a)),cy+r*np.sin(np.radians(a))) for a in np.linspace(a0,a1,n)]
h={'line':[ln['i0'],[[round(a,2),round(b,2)] for a,b in ln['W']]]}
hill=dict(k=1,noKerb=1,noLine=[-1e9,64.5],p=inv([(-46,26.3),(-12,26.0),(3,25.6),(26,27.2),(48,28.9),(53,28.6),(63,19.3)]),
  bands=[dict(p=inv([(-44,25.4),(-12,25.35),(-3.0,25.1)]),w=.7,c='rw',L=1.5,lift=.05),   # along the hillside, up to the white line
    dict(p=inv([(-2.95,25.2),(-2.95,6.2)]),w=.32,c='white',lift=.03), dict(p=inv([(-1.75,25.2),(-1.75,5.6)]),w=2.05,c='dark',lift=.012), # straight across the road, and the drain behind it
    dict(p=inv([(-2.8,7.6),(-2.8,6.4)]+arc(-1.1,6.4,1.7,180,270)+[(1.6,4.7)]),w=.75,c='rw',L=1.1,lift=.03),
    dict(p=inv([(-1.75,8.6),(-1.75,6.7)]+arc(-.95,6.7,.8,180,270,5)+[(1.4,5.9)]),w=.5,c='yellow',h=.12,lift=.02),
    dict(p=inv([(1.6,4.62),(11.2,4.62)]),w=.2,c='white',lift=.03),
    dict(p=inv([(11.2,4.75),(14.4,4.9),(17,5.9),(19.4,7.7)]),w=.75,c='rw',L=1.5,lift=.03)],
  ad=[inv([(1.5,5.4),(1.5,18.6),(12.3,18.6),(12.3,5.4)])],
  lines=[[inv([(0,19.9),(50,20.6)]),.16],[inv([(6,23.3),(46,25.2)]),.14],[inv([(-14,19.7),(-3.2,19.8)]),.16,.075]]+[[inv(arc(-5.7,16.4,3.6,180,360,17)),.16,.075],[inv([(-9.3,16.4),(-2.1,16.4)]),.16,.075]],
  zebra=[[inv([(32.4,18.2),(32.4,26)]),2.6]])
sea=dict(k=0,noLine=[-1e9,58],p=inv([(-24,16.0),(-18.3,14.0),(-16.6,1.0),(-16.1,-3.9),(21.4,-8.7),(33.2,3.6),(43,7.0)]),
  quay=inv([(-21.8,2.2),(-21.8,-10.4),(22.2,-10.6),(33.4,1.4),(41.5,4.9),(41,6.2),(33.0,3.5),(21.3,-8.95),(-16.3,-4.1),(-16.95,2.2)]),quayEdge=[0,4],
  jetty=dict(p=inv([(-21.4,-11.4),(-21.4,-16),(8.3,-16),(8.3,-11.4)]),y=-1.5),
  zebra=[[inv([(-14.7,12.4),(-14.7,1.0)]),2.35]], board=[dict(at=inv([(-24,7.5)])[0],face=inv([(0,2)])[0],w=8,h=2.8,y=3.4)])
h['open']=[hill,sea]
B=j['buildings']; h['flats']=[]
for i,H in ((376,28),(375,25),(377,28)):
    P=B[i]['p']; q=(np.array(P,float)-O)@R2.T; n=len(P); f=({376:[3],377:[0]}.get(i,[]))+[m for m in range(n) if abs(q[m][0]-q[(m+1)%n][0])>12 and (q[m][1]+q[(m+1)%n][1])/2<34]; h['flats'].append(dict(i=i,p=P,h=H,front=f))
j['hand']=h; open(p,'w').write(json.dumps(j,separators=(',',':'),ensure_ascii=False)); print('ok')
