import numpy as np, scipy.signal as ss
SR=48000
def sos(n,f,k): return ss.butter(n,f,k,fs=SR,output='sos')
def trim(x,r):
    e=np.sqrt(ss.sosfiltfilt(ss.butter(1,20,fs=r,output='sos'),x.astype(float)**2).clip(1e-10)); i=np.where(e>e.max()*.03)[0]; a=max(0,i[0]-int(.04*r)); b=min(len(x),i[-1]+int(.10*r)); return x[a:b]
def engine(n,g,rpm=10800,gain=.03): # what the driver's microphone picks up behind him: the engine, going up and down
    t=np.arange(n)/SR; f=rpm/60*3*(1+.09*np.sin(2*np.pi*.31*t+g.random()*6)+.02*np.sin(2*np.pi*1.7*t)); ph=2*np.pi*np.cumsum(f)/SR
    y=sum(np.sin(ph*k/2+g.random()*6)/(1+.35*abs(k-3)) for k in range(1,11)); return ss.sosfilt(sos(2,[260,2600],'band'),y/3+g.normal(size=n)*.5)*gain
def radio(x,r,drive=1.0,seed=1,driver=False,clicks=True,hiss=True):
    """a modern team radio: narrow, squeezed and a bit gritty, but every word clear"""
    g=np.random.default_rng(seed); x=ss.resample_poly(trim(x,r),SR//1000,r//1000); x=ss.sosfilt(sos(3,[270,3900],'band'),x); x=x/(np.sqrt((x**2).mean())+1e-9)*.16
    e=np.sqrt(ss.sosfilt(sos(1,9,'low'),x**2).clip(1e-7)); x=x/(.55+e*2.6); w=np.fft.rfft(x); fr=np.fft.rfftfreq(len(x),1/SR); w*=10**(4.5*np.exp(-(np.log2(np.maximum(fr,1)/2300)/.8)**2)/20); x=np.fft.irfft(w,len(x))
    x=np.tanh(x*2.3*drive)/2.3; pad=int(.13*SR); x=np.r_[np.zeros(pad),x,np.zeros(pad)]; n=ss.sosfilt(sos(2,[500,3600],'band'),g.normal(size=len(x)))*(.008 if hiss else 0)
    if driver: n=n+engine(len(x),g)
    y=x+n; k=int(.01*SR); y[:k]*=np.linspace(0,1,k); y[-k:]*=np.linspace(1,0,k)
    if clicks:
        t=np.arange(int(.045*SR))/SR; c=lambda f:np.sin(2*np.pi*f*t)*np.exp(-t*80)*.09; y[:len(t)]+=c(1250); y[-len(t):]+=c(850)
    return y
