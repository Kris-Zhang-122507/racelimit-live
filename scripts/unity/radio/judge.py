import glob,re,difflib,torch,numpy as np,pyworld as W,scipy.signal as ss
from transformers import WhisperProcessor,WhisperForConditionalGeneration
_d=glob.glob('/root/.cache/huggingface/hub/models--openai--whisper-base.en/snapshots/*')[0]
_p=WhisperProcessor.from_pretrained(_d); _m=WhisperForConditionalGeneration.from_pretrained(_d).eval()
_m=torch.ao.quantization.quantize_dynamic(_m,{torch.nn.Linear},dtype=torch.qint8)
NUM={'0':'zero','1':'one','2':'two','3':'three','4':'four','5':'five','6':'six','7':'seven','8':'eight','9':'nine','10':'ten'}
def words(t):
    t=re.sub(r'\[.*?\]|\(.*?\)|\*.*?\*','',t.lower()); t=re.sub(r'(\d+)\.(\d)',r'\1 point \2',t); t=re.sub(r"[^a-z0-9' ]",' ',t).replace("'",''); t=re.sub(r'\bp(\d)',r'p \1',t)
    return [NUM.get(w,w) for w in t.split()]
def heard(y,r):
    x=ss.resample_poly(y,16000,r).astype(np.float32)
    with torch.inference_mode(): i=_m.generate(_p(x,sampling_rate=16000,return_tensors='pt').input_features,max_new_tokens=90)
    return _p.batch_decode(i,skip_special_tokens=True)[0].strip()
def right(text,said): a,b=''.join(words(text)),''.join(words(said)); return difflib.SequenceMatcher(None,a,b,autojunk=False).ratio()
def lively(y,r):
    f,t=W.harvest(y.astype(np.float64),r,f0_floor=60,f0_ceil=600); v=f[f>0]
    if len(v)<8: return 0,0
    s=12*np.log2(v/np.median(v)); return float(np.median(v)),float(np.percentile(s,95)-np.percentile(s,5)) # the middle pitch, and how many semitones it moves over
