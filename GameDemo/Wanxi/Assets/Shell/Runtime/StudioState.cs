using System;
using System.IO;
using UnityEngine;
namespace Wanxi.Game {
 [Serializable] public sealed class StudioState {
  public bool lampOn,noteSeen,sketchStored,completed;public bool[] tools=new bool[3];public int strokes,lastPage;public string habitObject="",firstSketch="";
  public Vector2[] sketchPoints=new Vector2[0];public float sketchCoverage;
  public static string PathName=>Path.Combine(Application.persistentDataPath,"studio-life-v1.json");
  public static StudioState Load(){if(!GameSettings.Testing&&File.Exists(PathName))try{var s=JsonUtility.FromJson<StudioState>(File.ReadAllText(PathName));if(s!=null){if(s.tools==null||s.tools.Length!=3)s.tools=new bool[3];s.lastPage=Mathf.Clamp(s.lastPage,0,4);s.strokes=Mathf.Clamp(s.strokes,0,2);return s;}}catch(Exception e){Debug.LogWarning("Studio save reset: "+e.Message);}return new StudioState();}
  public void Save(){if(GameSettings.Testing)return;Directory.CreateDirectory(Application.persistentDataPath);File.WriteAllText(PathName,JsonUtility.ToJson(this,true));}
 }
}
