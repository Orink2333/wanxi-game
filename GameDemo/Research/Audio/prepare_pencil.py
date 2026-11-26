from pathlib import Path
import wave, json
import numpy as np

root=Path(__file__).resolve().parents[2]
source=root/'Research/Audio/Joseph-Sardin-Pencil-0221-original.wav'
with wave.open(str(source),'rb') as wav:
    rate=wav.getframerate()
    assert wav.getsampwidth()==2 and wav.getnchannels()==1
    samples=np.frombuffer(wav.readframes(wav.getnframes()),dtype='<i2').astype(np.float64)/32768
# A continuous passage from the recorded pencil; retain the natural contact pauses.
clip=samples[int(7.15*rate):int(10.75*rate)].copy()
clip-=clip.mean()
clip=np.tanh(clip*3.0)*.72
fade=int(.045*rate)
clip[:fade]*=np.linspace(0,1,fade)
clip[-fade:]*=np.linspace(1,0,fade)
out=root/'Wanxi/Assets/Resources/Sounds/PencilWriting.wav'
out.parent.mkdir(parents=True,exist_ok=True)
with wave.open(str(out),'wb') as wav:
    wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(rate)
    wav.writeframes((np.clip(clip,-1,1)*32767).astype('<i2').tobytes())
metrics={'source':'https://bigsoundbank.com/pencil-s0221.html','author':'Joseph SARDIN','license':'CC0','source_interval_seconds':[7.15,10.75],'output_seconds':len(clip)/rate,'sample_rate':rate,'peak':float(abs(clip).max()),'rms':float(np.sqrt(np.mean(clip**2)))}
(root/'Research/Audio/pencil-edit.json').write_text(json.dumps(metrics,indent=2),encoding='utf-8')
print(json.dumps(metrics))
