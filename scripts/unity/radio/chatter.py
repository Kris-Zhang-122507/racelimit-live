import time,glob,torch,numpy as np,soundfile as sf
torch.set_num_threads(2); t=time.time()
from chatterbox.tts_turbo import ChatterboxTurboTTS
M=ChatterboxTurboTTS.from_local(glob.glob('/root/.cache/huggingface/hub/models--ResembleAI--chatterbox-turbo/snapshots/*')[0],'cpu'); print('loaded',round(time.time()-t),M.sr,flush=True)
import librosa
_l=librosa.load
librosa.load=lambda *a,**k:(lambda r:(r[0].astype(np.float32),r[1]))(_l(*a,**k))
_rs=librosa.resample
librosa.resample=lambda *a,**k:_rs(*a,**k).astype(np.float32)
_n=M.norm_loudness; M.norm_loudness=lambda w,sr,target_lufs=-27:_n(w,sr,target_lufs).astype(np.float32)
M.DEC_COND_LEN=int(5.4*24000)
