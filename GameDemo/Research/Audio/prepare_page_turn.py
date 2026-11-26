"""Original paper Foley synthesis; no downloaded/reference-game samples."""
from pathlib import Path
import math,random,struct,wave,json
rate=44100;duration=.92;rng=random.Random(20261111)
low=mid=0.;values=[]
for i in range(round(rate*duration)):
    t=i/rate;n=rng.uniform(-1,1);low+=.045*(n-low);mid+=.42*(n-mid)
    friction=(mid-low)*.75+(n-mid)*.16
    swell=.48*math.exp(-((t-.17)/.065)**2)+.82*math.exp(-((t-.43)/.16)**2)+.24*math.exp(-((t-.73)/.07)**2)
    flutter=.86+.14*math.sin(2*math.pi*(31*t+7*t*t))
    edge=min(1,t/.02,(duration-t)/.035)
    crease=.035*math.sin(2*math.pi*(155*t-85*t*t))*math.exp(-((t-.28)/.09)**2)
    values.append((friction*swell*flutter+crease)*max(0,edge))
gain=.48/max(abs(x) for x in values);values=[x*gain for x in values]
out=Path(__file__).resolve().parents[2]/'Wanxi/Assets/Resources/Sounds/PageTurn.wav'
with wave.open(str(out),'wb') as wav:
    wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(rate);wav.writeframes(b''.join(struct.pack('<h',round(x*32767)) for x in values))
(Path(__file__).parent/'page-turn-synthesis.json').write_text(json.dumps({'method':'Original deterministic filtered-noise paper Foley','seconds':duration,'sample_rate':rate,'peak':.48,'rms':math.sqrt(sum(x*x for x in values)/len(values)),'output':str(out)},indent=2),encoding='utf-8')
print(out)
