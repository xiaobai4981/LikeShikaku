"""Generate original short, synthetic game cues and a pentatonic camp loop. No external audio sources."""
from pathlib import Path
import math, wave, array, random
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_LikeShikaku/Resources/Shikaku/Audio'
RATE = 22050

def save(name, data):
    peak = max(.001, max(abs(x) for x in data))
    pcm = array.array('h', (int(max(-1, min(1, x / max(1, peak))) * 26000) for x in data))
    with wave.open(str(OUT / (name + '.wav')), 'wb') as f:
        f.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        f.writeframes(pcm.tobytes())

def cue(notes, step=.1, duration=.5, drum=False):
    data=[0.] * int(RATE * duration)
    noise=random.Random(125)
    for n, freq in enumerate(notes):
        start=int(n * step * RATE)
        for i in range(min(int(RATE * .5), len(data)-start)):
            t=i/RATE
            env=min(1, t/.004) * math.exp(-t * (18 if drum else 9))
            sample=math.sin(2*math.pi*(freq*t + (freq*.02*(1-math.exp(-t*25)) if drum else 0)))
            sample += .22 * math.sin(2*math.pi*freq*2.01*t)
            if drum: sample += (noise.random()*2-1)*math.exp(-t*55)*.45
            data[start+i] += sample * env * .34
    return data

OUT.mkdir(parents=True,exist_ok=True)
specs={
 'Click':([880],.05,.13,False),
 'Deploy':([196,392,587.33],.045,.42,True),
 'Remove':([523.25,392],.07,.3,False),
 'Error':([146.83,138.59],.085,.32,True),
 'Hint':([659.25,783.99,987.77],.09,.65,False),
 'Victory':([392,493.88,587.33,783.99,987.77],.14,1.5,False),
 'Defeat':([293.66,246.94,196],.16,.9,False)}
for name,args in specs.items(): save(name,cue(*args))
# Exact 32-second loop. Quiet plucked pentatonic melody, no voice or third-party samples.
data=[0.] * (RATE*32)
scale=[196,220,261.626,293.665,329.628,392,440,523.251]
melody=[0,2,4,2,5,4,2,1,0,2,3,4,2,1,0,2,4,5,7,5,4,3,2,1,2,4,3,2,1,2,0,0]
for beat,note in enumerate(melody):
    start=beat*RATE
    for i in range(RATE*2):
        if start+i>=len(data): break
        t=i/RATE
        env=min(1,t/.012)*math.exp(-t*3)
        data[start+i] += (.15*math.sin(2*math.pi*scale[note]*t)+.035*math.sin(2*math.pi*scale[note]*2*t))*env
        if beat%4==0: data[start+i] += .08*math.sin(2*math.pi*98*t)*min(1,t/.03)*math.exp(-t*1.9)
# Last note decays to silence before the loop seam.
for i in range(RATE): data[-RATE+i] *= 1-i/RATE
save('Camp',data)
print('Created 8 original WAV assets in',OUT)
