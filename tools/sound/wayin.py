"""The way in's sounds, from real recordings (CC0): pages and paper laid on the movement computed by paper.py, and clothes for the crawl.

Needs numpy and ffmpeg. python wayin.py [folder for .wav files to listen to]
"""
import gzip
import subprocess
import sys
import wave
from pathlib import Path
import numpy as np

HERE=Path(__file__).parent
HZ=44100
# Recording, start in seconds, gain. In brackets, when its loudest part is heard and what the paper does then.
PEEL=(
    ('paper-3',.12,.34),       # [.3 to .5] the corner comes loose
    ('page_turn-5',.62,.62),   # [1.05, 1.2] the sheet peels away, its fold runs down
    ('page_turn-2',1.12,.95),  # [1.4] it turns over, at its fastest
    ('paper-5',1.40,.62),      # [1.5 to 1.85] it folds up while falling
    ('page_turn-4',1.71,.80),  # [1.9 to 2.05] it lands
    ('paper-1',2.08,.16),      # [2.2] it settles
)


def read(name):
    raw=subprocess.run(['ffmpeg','-loglevel','error','-i',HERE/f'source/{name}.mp3','-ac','1','-ar',str(HZ),'-f','f32le','-'],capture_output=True,check=True).stdout
    s=np.frombuffer(raw,'<f4').astype(float)
    k=int(.012*HZ)
    s[:k]*=np.linspace(0,1,k)
    s[-3*k:]*=np.linspace(1,0,3*k)
    return s


CRAWL=(('cloth3',0,.8),('cloth1',.36,.6))


def mix(layers,length,level):
    out=np.zeros(int(length*HZ))
    for name,start,gain in layers:
        s=read(name)
        i=int(start*HZ)
        s=s[:len(out)-i]
        out[i:i+len(s)]+=s*gain
    # A little less hiss, no rumble: paper across the room, not next to the ear.
    f=np.fft.rfftfreq(len(out),1/HZ)
    spectrum=np.fft.rfft(out)*(1/np.sqrt(1+(f/6500)**4))*(1/np.sqrt(1+(110/np.maximum(f,1))**4))
    out=np.fft.irfft(spectrum,len(out))
    out=np.tanh(out*1.1)/1.1
    w=int(.1*HZ)
    loud=np.sqrt(np.convolve(out**2,np.ones(w)/w,'same')).max()
    out*=level/loud
    k=int(.25*HZ)
    out[-k:]*=np.linspace(1,0,k)
    return out


def save(name,s,listen):
    pcm=np.round(np.clip(s,-1,1)*32767).astype('<i2')
    # Differences pack better.
    (HERE.parent.parent/f'assets/{name}.bin.gz').write_bytes(gzip.compress(b'BMS1'+np.array([HZ,len(pcm)],'<i4').tobytes()+np.diff(pcm,prepend=np.int16(0)).tobytes(),mtime=0))
    if listen:
        with wave.open(f'{listen}/{name}.wav','wb') as f:
            f.setnchannels(1); f.setsampwidth(2); f.setframerate(HZ); f.writeframes(pcm.tobytes())
    w=HZ//10
    print(name,'peak %.2f, loudness every 0.1 s:'%abs(s).max(),*(np.sqrt((s[:len(s)//w*w].reshape(-1,w)**2).mean(1))*1000).astype(int))


if __name__=='__main__':
    listen=sys.argv[1] if len(sys.argv)>1 else None
    save('sound_peel',mix(PEEL,2.6,.085),listen)
    save('sound_crawl',mix(CRAWL,1,.06),listen)
