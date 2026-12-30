import numpy as np,subprocess as sp,sys
from pathlib import Path as P
def read(fn,sr=44100):
 return np.frombuffer(sp.check_output(['ffmpeg','-v','error','-i',str(fn),'-f','f32le','-ac','1','-ar',str(sr),'pipe:1']),'<f4')
def db(x):return 20*np.log10(np.maximum(x,1e-8))
def rms(x):return np.mean(x*x)**.5
def stats(x,sr=44100):
 w=np.abs(np.fft.rfft(x))**2;f=np.arange(len(w))*sr/len(x)
 return f'{len(x)/sr:.2f}s peak {db(max(abs(x))):.1f} rms {db(rms(x)):.1f} maxHz {f[w.argmax()]:.1f} <250Hz {100*w[f<250].sum()/w.sum():.0f}%'
if __name__=='__main__':
 for fn in list(P('.').glob('*.mp3'))+[P('E:/Code/封地之上/Fief/Assets/Resources/Audio/SFX')/(n+'.wav') for n in ['urgent','year_review','staff_plus']]:
  x=read(fn)
  step=2205 if len(x)<441000 else 8820
  print(fn.stem,stats(x),step/44100)
  print(''.join(' .:-=+*#%@'[int(np.clip((db(rms(x[j:j+step]))-db(max(abs(x)))+47)/5,0,9))] for j in range(0,len(x),step))[:260])
