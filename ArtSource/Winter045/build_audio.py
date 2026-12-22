"""Reproducible winter cues: existing CC0 Kenney recordings + original additive bells."""
from pathlib import Path
import array
import math
import wave

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Resources/Audio/Licensed"
RATE = 44100

def recording(name):
    with wave.open(str(OUT / (name + ".wav")), "rb") as sound:
        assert sound.getnchannels() == 1 and sound.getsampwidth() == 2 and sound.getframerate() == RATE
        return [x / 32768 for x in array.array("h", sound.readframes(sound.getnframes()))]

def layer(target, source, start, gain, speed=1):
    offset = int(start * RATE)
    for i in range(min(len(target)-offset, int(len(source)/speed))):
        target[offset+i] += source[int(i*speed)] * gain

def bell(target, start, frequency, gain, duration=.45):
    offset = int(start * RATE)
    for i in range(min(len(target)-offset, int(duration*RATE))):
        t = i / RATE
        envelope = min(1, t/.004) * math.exp(-t*9) * min(1, (duration-t)/.03)
        partials = sum(math.sin(2*math.pi*frequency*ratio*t)*level for ratio,level in ((1,1),(2.01,.3),(2.76,.13)))
        target[offset+i] += partials*envelope*gain

def save(name, samples):
    peak=max(abs(x) for x in samples)
    # Preserve 3 dB peak headroom before the runtime voice mix.
    gain=.7/max(peak,.7)
    for i in range(len(samples)):
        samples[i] *= gain * min(1, i/(RATE*.004), (len(samples)-1-i)/(RATE*.015))
    with wave.open(str(OUT/(name+".wav")),"wb") as sound:
        sound.setparams((1,2,RATE,0,"NONE","not compressed"))
        sound.writeframes(array.array("h",(round(x*32767) for x in samples)).tobytes())

impact=[0.0]*int(RATE*.58)
layer(impact,recording("Frost"),0,.72,1.18)
layer(impact,recording("Break"),.015,.27,1.32)
bell(impact,.025,1174.66,.15)
bell(impact,.065,1760,.075,.38)
save("FrostImpact",impact)

arrival=[0.0]*int(RATE*1.15)
layer(arrival,recording("Assembly"),0,.64,1.05)
for start,pitch in ((.10,587.33),(.26,880),(.43,1174.66)):
    bell(arrival,start,pitch,.19,.65)
save("WinterArrival",arrival)
