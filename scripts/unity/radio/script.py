"""Reads Resources/RL_Radio/lines.txt and works out every piece each voice has to say (the same pieces TeamRadio.cs asks for)."""
import re, os
HERE=os.path.dirname(os.path.abspath(__file__)); RES=os.path.join(HERE,'../../../unity/com.racelimit.game/Runtime/Resources/RL_Radio')
VOICES={'calma':'c','calmb':'c','frienda':'f','friendb':'f','stricta':'s','strictb':'s','jokera':'j','jokerb':'j','drivera':'d','driverb':'d'}
N='zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty'.split()
def num(n): return N[n] if n<=20 else 'twenty '+N[n-20] if n<30 else {30:'thirty',40:'forty',50:'fifty',60:'sixty'}[n]
def cap(s): return s[0].upper()+s[1:]
WHO='Kaine Roswell Velasco Marlowe Kessler Trevik Novak Astor Axinov Omran Halden Cyon Voronin Texier Orbach Itani Mercer Idara Brandt Voxley'.split()
TYRE=['Softs','Mediums','Hards','Inters','Full wets']
GAP=['One tenth.']+[cap(N[k])+' tenths.' for k in range(2,10)]+['One second.']+[cap(N[a])+(' point '+N[b] if b else ' seconds')+'.' for a in range(1,4) for b in range(10) if (a,b)!=(1,0)]+[cap(num(k))+' seconds.' for k in (4,5,6,7,8,9,10,11,12,15,20,30)]+['A long way.']
POS=[f'P {N[k]}.' for k in range(1,21)]
LAPS=['One lap.']+[cap(num(k))+' laps.' for k in (2,3,4,5,6,7,8,9,10,12,15,20,25,30,40,50)]
MIN=['One minute.']+[cap(num(k))+' minutes.' for k in (2,3,5,10)]
TURN=[f'Turn {num(k)}!' for k in range(1,25)]
NAMES=open(os.path.join(RES,'names.txt')).read().split()
def lines():
    i=None
    for l in open(os.path.join(RES,'lines.txt')):
        l=l.strip()
        if not l or l[0]==';': continue
        if l[0]=='#': i=l[1:]; continue
        h,t=l.split(' ',1); w,m=h.split('.'); yield i,w,m,t.strip()
def pieces(voice):
    k=VOICES[voice]; out={}
    def add(m,t,part=False):
        t=t.strip()
        if t: out.setdefault(m+'|'+t,(m,t,part))
    for i,w,m,t in lines():
        if w[0]!=k and not (w[0]=='*' and k!='d'): continue
        for p in re.split(r'(\{\w+\})',t):
            if p[:1]!='{': add(m,p)
    if k!='d':
        for p in GAP+POS+LAPS+MIN: add('calm',p,True)
        for p in TURN: add('urgent',p,True)
        for p in WHO+NAMES: add('calm',p+'.',True)
    for p in TYRE: add('calm',p+'.',True)
    return list(out.values())
if __name__=='__main__':
    tot=0
    for v in VOICES: p=pieces(v); tot+=len(p); print(v,len(p),sum(len(q[1]) for q in p if not q[2]), 'of them lines:', sum(not q[2] for q in p))
    print(tot)
