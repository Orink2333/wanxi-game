using System;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using Unity.Collections;

public static class PvEncoder {
    public static void Encode() {
        string root=Environment.GetEnvironmentVariable("WANXI_PV_ROOT");
        int count=int.Parse(Environment.GetEnvironmentVariable("WANXI_PV_FRAMES") ?? "1800");
        string output=Path.Combine(root,count==1800?"Wanxi_PV_V04_60s.mp4":"encode-test.mp4");
        var video=new VideoTrackEncoderAttributes(new H264EncoderAttributes{gopSize=30,numConsecutiveBFrames=0,profile=VideoEncodingProfile.H264High}){
            frameRate=new MediaRational(30),width=1280,height=720,targetBitRate=10000000
        };
        var importer=(AudioImporter)AssetImporter.GetAtPath("Assets/Music.mp3");
        var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;
        importer.defaultSampleSettings=settings;importer.SaveAndReimport();
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music.mp3");clip.LoadAudioData();
        var music=new float[clip.samples*clip.channels];if(!clip.GetData(music,0))throw new Exception("Original music decode failed");
        int block=clip.frequency/30*clip.channels;
        var audio=new AudioTrackAttributes{sampleRate=new MediaRational(clip.frequency),channelCount=(ushort)clip.channels,language="zh"};
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var samples=new NativeArray<float>(block,Allocator.Persistent);
        try {
            using(var encoder=new MediaEncoder(output,video,audio)){
                for(int i=0;i<count;i++){
                    texture.LoadImage(File.ReadAllBytes(Path.Combine(root,"frames",i.ToString("D5")+".jpg")));
                    if(!encoder.AddFrame(texture))throw new Exception("Rejected video frame "+i);
                    for(int j=0;j<samples.Length;j++){
                        samples[j]=music[i*block+j];
                    }
                    if(!encoder.AddSamples(samples))throw new Exception("Rejected audio block "+i);
                    if(i%150==0)Debug.Log("WANXI_PV_FRAME "+i+"/"+count);
                }
            }
            File.WriteAllText(Path.Combine(root,"encode-result.txt"),"PASS "+count+" frames at 30fps; "+clip.frequency+"Hz channels="+clip.channels+" source duration="+clip.length+"; "+output);
            Debug.Log("WANXI_PV_PASS "+output);
        } finally {samples.Dispose();UnityEngine.Object.DestroyImmediate(texture);}
    }
}
