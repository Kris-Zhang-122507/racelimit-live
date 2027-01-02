"""Makes the radio voices: every piece in script.py, for each invented voice, checked by listening back to it.
   python make.py VOICE...      clips go to $RADIO_WORK/clips/VOICE/*.wav (kept, so it can be stopped and run again)
   python make.py pack          squeezes them like a radio and packs each voice into one .ogg with a list of where each piece is
Needs: chatterbox-tts (MIT), whisper-base.en, and the acted moods in $RADIO_WORK (ref_VOICE.wav, mood/VOICE_MOOD.wav)."""
import sys, os, re, time, glob, hashlib, numpy as np, soundfile as sf
W_=os.environ.get('RADIO_WORK','/tmp/voice'); import script as T
REF={'calma':'george','frienda':'emma','stricta':'daniel','jokera':'michael'}
KOKORO={'calma':'bm_george','calmb':'bf_alice','frienda':'bf_emma','friendb':'bm_lewis','stricta':'bm_daniel','strictb':'bf_isabella','jokera':'am_michael','jokerb':'bm_fable','drivera':'am_fenrir','driverb':'af_bella'} # (the voice each was grown from: it says the numbers and names, which need no acting)
TEMP={'calm':.7,'joke':.85,'angry':.85,'urgent':.85,'happy':.88}
def path(v,m,t): return f"{W_}/clips/{v}/{hashlib.md5((m+'|'+t).encode()).hexdigest()[:12]}.wav"
def ref(v,m):
    r=REF.get(v,v); f=f'{W_}/mood/{r}_{m}.wav'
    return f if m!='calm' and os.path.exists(f) else f'{W_}/ref_{r}.wav'
def make(vs):
    exec(open(os.path.join(T.HERE,'chatter.py')).read(),globals()); import judge as J, air; global M; import contextlib, io
    from transformers.utils import logging as L; L.set_verbosity_error()
    for v in vs:
        os.makedirs(f'{W_}/clips/{v}',exist_ok=True); P=sorted([p for p in T.pieces(v) if not p[2]],key=lambda p:(ref(v,p[0]),p[0],p[1])); last=None; t0=time.time(); n=0; bad=[]
        for m,t,_ in P:
            f=path(v,m,t)
            if os.path.exists(f): continue
            if ref(v,m)!=last:
                last=ref(v,m)
                with contextlib.redirect_stdout(io.StringIO()): M.prepare_conditionals(last)
            say=t.replace('[','').replace(']',''); tag='[laugh] ' if say.startswith('Ha ha') else ''; best=None; letters=len(re.sub('[^a-z]','',say.lower())); name=t[:-1] in T.NAMES or t[:-1] in T.WHO
            for j in range(5):
                torch.manual_seed(int(hashlib.md5((m+t).encode()).hexdigest()[:6],16)+j)
                with contextlib.redirect_stdout(io.StringIO()),contextlib.redirect_stderr(io.StringIO()): w=M.generate(tag+say,temperature=TEMP[m] if j<3 else .6).squeeze().numpy()
                w=air.trim(w,M.sr); d=len(w)/M.sr; q=J.right(say,J.heard(np.r_[np.zeros(4800,np.float32),w,np.zeros(4800,np.float32)],M.sr)); lo,hi=.16+.035*letters,.75+.115*letters+.25*len(re.findall('[.,!?]',say[:-1]))
                s=q-(0 if lo<=d<=hi else .25+.2*abs(d-np.clip(d,lo,hi))); 
                if best is None or s>best[0]: best=(s,w)
                if s>=(.6 if name else .95): break
            sf.write(f,best[1],M.sr); n+=1; total=globals()['DONE']=globals().get('DONE',0)+1
            if total>=40: print('pause',v,n,flush=True); os._exit(7) # (its memory grows: start afresh)
            if best[0]<(.45 if name else .85): bad.append((round(best[0],2),m,t))
            if n%40==0: print(v,n,'of',len(P),round(time.time()-t0),'s, doubtful',len(bad),flush=True)
        print(v,'finished:',n,'made,',round(time.time()-t0),'s; doubtful:',bad,flush=True)
def parts(vs):
    sys.path.insert(0,W_); os.chdir(W_); import emo, air; K=emo.K; import scipy.signal as ss, pyworld as W
    for v in vs:
        os.makedirs(f'{W_}/clips/{v}',exist_ok=True); n=0; k=KOKORO[v]
        for m,t,p in T.pieces(v):
            f=path(v,m,t)
            if not p or os.path.exists(f): continue
            x,r=K.create(t,voice=k,speed=1.08 if m=='calm' else 1.18,lang='en-us' if k[0]=='a' else 'en-gb')
            if m=='urgent': # (the turn numbers, shouted: higher, and swinging further)
                x=x.astype(np.float64); f0,tt=W.harvest(x,r,f0_floor=60,f0_ceil=450); f0=W.stonemask(x,f0,tt,r); sp=W.cheaptrick(x,f0,tt,r); ap=W.d4c(x,f0,tt,r); vo=f0>0; c=np.exp(np.log(f0[vo]).mean()); g=f0.copy(); g[vo]=c*1.28*(f0[vo]/c)**1.35; x=W.synthesize(g,sp,ap,r)
            sf.write(f,air.trim(x,r),r); n+=1
        print(v,'numbers and names:',n,flush=True)
def pack(vs):
    import subprocess, air; from fractions import Fraction; import scipy.signal as ss
    for v in vs:
        P=T.pieces(v); out=[np.zeros(1600)]; at=1600; idx=[]; miss=0
        for k,(m,t,p) in enumerate(sorted(P,key=lambda q:q[1])):
            f=path(v,m,t)
            if not os.path.exists(f): miss+=1; continue
            x,r=sf.read(f); b=BEEP.get((v,t))
            if b: n0,n1=int(b[0]*r),int(b[1]*r); x[n0:n1]=np.sin(2*np.pi*1000*np.arange(n1-n0)/r)*np.sqrt((x**2).mean())*1.3
            y=air.radio(x,r,{'calm':1.0,'joke':1.05,'happy':1.45,'urgent':1.5,'angry':1.45}[m],k,clicks=False,hiss=False); y=ss.resample_poly(y,1,3)  # (16,000 a second is plenty for a radio)
            idx.append(f"{at/16000:.3f} {len(y)/16000:.3f} {m}|{t}"); gap=np.zeros(2240); out+=[y,gap]; at+=len(y)+len(gap)
        z=np.concatenate(out); z=z/max(1e-9,np.percentile(abs(z),99.95))*.8; z=np.clip(z,-.97,.97); sf.write('/tmp/voice/pack.wav',z,16000)
        subprocess.run(['ffmpeg','-y','-v','error','-i','/tmp/voice/pack.wav','-c:a','libvorbis','-q:a','3','-map_metadata','-1',f'{T.RES}/{v}.ogg'],check=True); open(f'{T.RES}/{v}_list.txt','w').write('\n'.join(idx)+'\n'); print(v,len(idx),'pieces,',round(at/16000),'s,',os.path.getsize(f'{T.RES}/{v}.ogg')//1000,'kB; missing',miss)
BEEP={} # ((voice, line): where the word to beep out is, in seconds)
try: exec(open(os.path.join(T.HERE,'beeps.py')).read())
except FileNotFoundError: pass
if __name__=='__main__':
    os.environ['HF_HUB_OFFLINE']='1'
    if sys.argv[1]=='pack': pack(sys.argv[2:] or [v for v in T.VOICES if os.path.isdir(f'{W_}/clips/{v}')])
    elif sys.argv[1]=='parts': parts(sys.argv[2:] or list(KOKORO))
    else: make(sys.argv[1:])
