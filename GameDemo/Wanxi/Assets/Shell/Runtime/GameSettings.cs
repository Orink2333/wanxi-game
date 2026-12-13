using System;
using System.IO;
using UnityEngine;

namespace Wanxi.Game {
    [Serializable] public sealed class Preferences {
        public float music=.40f,effects=.75f,textSpeed=.55f;
        public int mixVersion;
        public bool fullscreen,reduceMotion;
    }
    public static class GameSettings {
        public static Preferences Data {get;private set;}
        public static bool Testing => Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-wanxi-game-test");
        public static string SavePath => Path.Combine(Application.persistentDataPath,"preferences-v1.json");
        public static void Load() {
            if(Data!=null)return;
            Data=new Preferences();
            if(!Testing&&File.Exists(SavePath)) {try{Data=JsonUtility.FromJson<Preferences>(File.ReadAllText(SavePath))??new Preferences();}catch(Exception e){Debug.LogWarning("Settings reset: "+e.Message);}}
            if(Data.mixVersion<1){if(Mathf.Abs(Data.music-.65f)<.005f)Data.music=.40f;Data.mixVersion=1;}
            Sanitize();
        }
        public static void Sanitize() {Data.music=Mathf.Clamp01(Data.music);Data.effects=Mathf.Clamp01(Data.effects);Data.textSpeed=Mathf.Clamp01(Data.textSpeed);}
        public static void Save() {Sanitize();if(!Testing){Directory.CreateDirectory(Application.persistentDataPath);File.WriteAllText(SavePath,JsonUtility.ToJson(Data,true));}}
        public static float Duration(float v)=>(Data!=null && Data.reduceMotion) ? .05f : v;
    }
    [Serializable] public sealed class ChapterEntry {public string id,title,subtitle,scene;public bool playable=true;}
}
