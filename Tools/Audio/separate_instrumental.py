"""Local MDX instrumental inference. STFT layout matches UVR's published STFT.
Model and parameters: TRvlvr/model_repo, application_data/mdx_model_data.
No uploaded audio, original source is read-only.
"""
from pathlib import Path
import sys,math,time,json,hashlib
ROOT=Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT/'packages'))
sys.path.insert(0,str(ROOT/'dml_packages'))
import numpy as np
import soundfile as sf
import onnxruntime as ort
from scipy.signal import resample_poly
from scipy.fft import rfft,irfft

MODEL=ROOT/'models/UVR-MDX-NET-Inst_HQ_3.onnx'
SOURCE=Path(r'C:\Users\Administrator\Downloads\Ayumu Imazu - 結び.mp3')
OUT=ROOT.parents[1]/'Audio/Production';OUT.mkdir(exist_ok=True)
NFFT=6144;HOP=1024;NF=3072;NT=256;SIZE=HOP*(NT-1);TRIM=NFFT//2
WIN=np.hanning(NFFT+1)[:-1].astype(np.float32)

def stft(x):
    padded=np.pad(x,((0,0),(TRIM,TRIM)),mode='reflect')
    framed=np.lib.stride_tricks.sliding_window_view(padded,NFFT,axis=-1)[:,::HOP,:]
    spec=rfft(framed*WIN,axis=-1,workers=2).transpose(0,2,1)
    return np.stack((spec.real,spec.imag),axis=1).reshape(1,4,NFFT//2+1,-1).astype(np.float32)

def istft(spec):
    b=spec.reshape(2,2,spec.shape[-2],spec.shape[-1])
    c=(b[:,0]+1j*b[:,1]).transpose(0,2,1)
    if c.shape[-1]<NFFT//2+1:c=np.pad(c,((0,0),(0,0),(0,NFFT//2+1-c.shape[-1])))
    chunks=irfft(c,n=NFFT,axis=-1,workers=2)*WIN
    length=HOP*(c.shape[1]-1)+NFFT
    out=np.zeros((2,length),np.float32);den=np.zeros(length,np.float32)
    for i in range(c.shape[1]):
        a=i*HOP;out[:,a:a+NFFT]+=chunks[:,i];den[a:a+NFFT]+=WIN*WIN
    out/=np.maximum(den,1e-8)
    return out[:,TRIM:-TRIM]

def main():
    start=time.time()
    x,sr=sf.read(SOURCE,dtype='float32',always_2d=True)
    if x.shape[1]!=2:raise ValueError('Expected stereo input')
    original_frames=len(x)
    if sr!=44100:
        g=math.gcd(sr,44100);x=resample_poly(x,44100//g,sr//g,axis=0).astype(np.float32)
    x=x.T.copy();length=x.shape[1]
    test=np.random.default_rng(0).normal(0,.01,(2,SIZE)).astype(np.float32)
    err=float(np.max(abs(istft(stft(test))-test)))
    if err>1e-5:raise ValueError('STFT roundtrip failed '+str(err))
    model_hash=hashlib.md5(MODEL.read_bytes()[-10000*1024:]).hexdigest()
    config=json.loads((ROOT/'sources/model_data.json').read_text())[model_hash]
    assert config['primary_stem']=='Instrumental' and config['mdx_n_fft_scale_set']==NFFT
    options=ort.SessionOptions();options.intra_op_num_threads=6;options.inter_op_num_threads=1
    options.enable_mem_pattern=False;options.execution_mode=ort.ExecutionMode.ORT_SEQUENTIAL
    providers=['DmlExecutionProvider','CPUExecutionProvider'] if 'DmlExecutionProvider' in ort.get_available_providers() else ['CPUExecutionProvider']
    session=ort.InferenceSession(str(MODEL),sess_options=options,providers=providers)
    print('PROVIDERS '+str(session.get_providers()),flush=True)
    step=SIZE//2
    mixture=np.pad(x,((0,0),(TRIM,SIZE+TRIM)))
    result=np.zeros_like(mixture);weight=np.zeros(mixture.shape[1],np.float32)
    window=np.hanning(SIZE).astype(np.float32)
    indices=list(range(0,length+TRIM,step))
    for k,a in enumerate(indices):
        chunk=mixture[:,a:a+SIZE]
        spec=stft(chunk)[:,:,:NF,:].copy();spec[:,:,:3,:]=0
        # Polarity ensemble removes asymmetric model noise, as in UVR's denoise option.
        pos=session.run(None,{'input':spec})[0]
        neg=session.run(None,{'input':-spec})[0]
        separated=istft((pos-neg)*.5)*float(config['compensate'])
        result[:,a:a+SIZE]+=separated*window
        weight[a:a+SIZE]+=window
        elapsed=time.time()-start
        print(f'SEPARATE {k+1}/{len(indices)} | elapsed {elapsed:.1f}s | ETA {(elapsed/(k+1))*(len(indices)-k-1):.1f}s',flush=True)
    inst=(result/np.maximum(weight,1e-8))[:,TRIM:TRIM+length].T
    peak=float(np.max(abs(inst)));gain=min(1,.98/max(peak,1e-8));inst*=gain
    if not np.isfinite(inst).all():raise ValueError('Nonfinite output')
    wav=OUT/'Ayumu Imazu - 結び_伴奏.wav';mp3=OUT/'Ayumu Imazu - 結び_伴奏.mp3'
    sf.write(wav,inst,44100,subtype='PCM_24')
    sf.write(mp3,inst,44100,format='MP3',bitrate_mode='CONSTANT',compression_level=0.0)
    # Save a short chorus-area preview for quick listening, without changing the full file.
    sf.write(OUT/'結び_伴奏试听_30秒.mp3',inst[44100*45:44100*75],44100,format='MP3',bitrate_mode='CONSTANT',compression_level=0.0)
    report={'input':str(SOURCE),'input_sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
      'original_seconds':original_frames/sr,'output_seconds':len(inst)/44100,'sample_rate':44100,'channels':2,
      'model':MODEL.name,'model_md5_uvr':model_hash,'model_config':config,'stft_roundtrip_max_error':err,
      'overlap':.5,'polarity_ensemble':True,'peak_before_gain':peak,'gain':gain,
      'elapsed_seconds':time.time()-start,'outputs':[str(wav),str(mp3)],
      'note':'AI separated instrumental; not an official instrumental master. No listening-based quality claim.'}
    (OUT/'結び_分离记录.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    for p in [wav,mp3]:print(str(p),sf.info(p),flush=True)
    print('COMPLETE',flush=True)

if __name__=='__main__':main()
