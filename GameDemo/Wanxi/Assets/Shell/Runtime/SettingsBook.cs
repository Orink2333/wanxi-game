using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wanxi.NotebookCurl;
namespace Wanxi.Game {
 public sealed class SettingsBook:MonoBehaviour {
  [Serializable]public sealed class Part {public string id;public float x,y,w,h,aspect;public Rect UV=>new Rect(x,y,w,h);}
  [Serializable]sealed class Atlas {public Part[] entries;}
  public RectTransform Root {get;private set;}
  public BoundNotebookLeaf Front {get;private set;}
  public BoundNotebookLeaf Back {get;private set;}
  public float Flight {get;private set;}
  public float Angle {get;private set;}
  public Vector3 BindingTopWorld=>Front.transform.TransformPoint(Front.BindingTop);
  public Vector3 BindingBottomWorld=>Front.transform.TransformPoint(Front.BindingBottom);
  public bool CoverVisible=>coverPair.gameObject.activeSelf;
  public Texture2D Texture {get;private set;}
  public Texture2D CleanPlate {get;private set;}
  public Texture2D BookCutout {get;private set;}
  readonly Dictionary<string,Part> parts=new Dictionary<string,Part>();
  LeafShadow cast;
  RectTransform content,coverPair,turnPair;RawImage rings,paper;CanvasGroup tabs,bookOpacity,homeGhost;BoundNotebookLeaf coverFront,coverBack;Material focus,bookExtract;RenderTexture softDesk,cleanDesk;
  public DeskScatter Scatter {get;private set;}
  RectTransform liveWatch;Vector2 liveWatchHome;
  public DeskNotebookBridge DeskBridge {get;private set;}
  public float BookOpacity=>bookOpacity.alpha;
  public bool UsedPrewarmedDesk {get;private set;}
  public readonly Vector2 HomePosition=new Vector2(-561.80435f,411.73913f);
  public readonly Vector2 FocusPosition=new Vector2(35,-2);
  bool paused;
  public void Build(CanvasGroup controls,bool chapter=false){
   paused=chapter;
   foreach(var p in JsonUtility.FromJson<Atlas>(Resources.Load<TextAsset>("SettingsBook/catalog").text).entries)parts[p.id]=p;
   UsedPrewarmedDesk=SettingsDeskCache.Ready;SettingsDeskCache.Prepare();Texture=SettingsDeskCache.Atlas;CleanPlate=SettingsDeskCache.Plate;BookCutout=SettingsDeskCache.Cutout;cleanDesk=SettingsDeskCache.Clean;softDesk=SettingsDeskCache.Blurred;GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
   if(!paused){
   Scatter=gameObject.AddComponent<DeskScatter>();Scatter.Build(transform);
   BuildHomeGhost();
   DeskBridge=GameArt.Rect("Original desk notebook seamless bridge",transform,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<DeskNotebookBridge>();DeskBridge.Source=SettingsDeskCache.Home;DeskBridge.raycastTarget=false;bookExtract=new Material(Shader.Find("Wanxi/DeskBookExtract"));bookExtract.SetTexture("_Cutout",BookCutout);bookExtract.SetTexture("_Atlas",Texture);var c=parts["cover"];var r=parts["rings"];bookExtract.SetVector("_Cover",new Vector4(c.x,c.y,c.w,c.h));bookExtract.SetVector("_Rings",new Vector4(r.x,r.y,r.w,r.h));bookExtract.SetFloat("_RingHeight",120/r.aspect);DeskBridge.material=bookExtract;
   }
   Root=GameArt.Rect("Flying approved notebook",transform,FocusPosition,new Vector2(560,746));
   bookOpacity=Root.gameObject.AddComponent<CanvasGroup>();
   Picture("cover",Root,Vector2.zero,560,"Pink rear cover");
   turnPair=GameArt.Rect("Turning leaf pair",Root,Vector2.zero,Vector2.zero);
   paper=Picture("paper",Root,Vector2.zero,556,"Approved cream paper");
   var tabRoot=GameArt.Rect("Painted top tabs",Root,Vector2.zero,Vector2.zero);tabs=tabRoot.gameObject.AddComponent<CanvasGroup>();
   string[] ids={"display","audio","reading"};for(int i=0;i<3;i++)Picture("tab-"+ids[i],tabRoot,new Vector2(-150+i*150,385),125);
   content=controls.GetComponent<RectTransform>();content.SetParent(Root,false);Arrange(content);
   cast=GameArt.Rect("Page turn shadow",turnPair,new Vector2(8,0),new Vector2(532,702)).gameObject.AddComponent<LeafShadow>();
   cast.raycastTarget=false;
   Front=Leaf("Captured settings on turning page",turnPair,false);Back=Leaf("Blank back of turning page",turnPair,true);
   coverPair=GameArt.Rect("Cover pair hinged at the rings",Root,Vector2.zero,Vector2.zero);coverFront=Leaf("Pink front cover",coverPair,false);coverBack=Leaf("Pink back cover",coverPair,true);coverFront.rectTransform.sizeDelta=coverBack.rectTransform.sizeDelta=new Vector2(528,746);
   rings=Picture("rings",Root,new Vector2(-278,0),120,"Stationary left binding rings");
   SetFlight(0);SetCover(0);turnPair.gameObject.SetActive(false);
  }
  RawImage Picture(string id,Transform parent,Vector2 p,float width,string name=null){var part=parts[id];var image=GameArt.Rect(name??id,parent,p,new Vector2(width,width/part.aspect)).gameObject.AddComponent<RawImage>();image.texture=Texture;image.uvRect=part.UV;image.material=StudioArt.Cut;image.raycastTarget=false;return image;}
  BoundNotebookLeaf Leaf(string name,Transform parent,bool back){var rt=GameArt.Rect(name,parent,new Vector2(-250,0),new Vector2(528,710));rt.pivot=new Vector2(0,.5f);var leaf=rt.gameObject.AddComponent<BoundNotebookLeaf>();leaf.raycastTarget=false;return leaf;}
  public void SetFlight(float p){
   // When a staged layout is in use the old baked desk would flash during the flight.
   if(paused){
    Flight=Mathf.Clamp01(p);
    float f=Mathf.SmoothStep(0,1,Flight);
    bookOpacity.alpha=Mathf.Clamp01(f*4);
    Root.anchoredPosition=Vector2.Lerp(new Vector2(-100,650),FocusPosition,f);
    Root.localScale=Vector3.one*Mathf.Lerp(.68f,1,f);
    Root.localRotation=Quaternion.Euler(0,0,7*(1-f));
    return;
   }
   var layout=GameShell.Instance.Layout;
   if(layout!=null){
    Flight=Mathf.Clamp01(p);
    float opening=Mathf.SmoothStep(0,1,Flight);
    Scatter.SetVisible(false);
    DeskBridge.enabled=false;
    homeGhost.alpha=0;
    bookOpacity.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.46f,opening));
    Root.anchoredPosition=Vector2.Lerp(layout.NotebookPosition,FocusPosition,opening)+Vector2.up*(24*Mathf.Sin(opening*Mathf.PI));
    Root.localScale=Vector3.one*Mathf.Lerp(.52f,1,opening);
    Root.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-9,0,opening));
    return;
   }
   Flight=Mathf.Clamp01(p);float t=.5f-.5f*Mathf.Cos(Flight*Mathf.PI);Root.anchoredPosition=Vector2.Lerp(HomePosition,FocusPosition,t)+new Vector2(0,Mathf.Sin(t*Mathf.PI)*28);Root.localScale=new Vector3(Mathf.Lerp(.78f,1,t),Mathf.Lerp(.42f,1,t),1);Root.localRotation=Quaternion.identity;Scatter.SetProgress(t);if(liveWatch!=null)liveWatch.anchoredPosition=liveWatchHome+Scatter.Offset(9);bool landed=Flight>=1;bookOpacity.alpha=landed?1:0;homeGhost.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.38f,t));DeskBridge.SetPose(Root,t,landed?0:1);}
  public void SetCover(float degrees){Angle=degrees;coverPair.gameObject.SetActive(degrees<359.9f);coverFront.material=coverBack.material=StudioArt.Cut;coverFront.SetPaper(Texture,parts["cover"].UV,degrees,false);coverBack.SetPaper(Texture,parts["cover"].UV,degrees,true);Order(coverPair,degrees);tabs.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(100,250,degrees));}
  void Order(RectTransform pair,float degrees){if(Mathf.Abs(degrees)>180)pair.SetSiblingIndex(1);else pair.SetSiblingIndex(content.GetSiblingIndex()+1);rings.transform.SetAsLastSibling();}
  public void SetTurn(Texture snapshot,Rect uv,float degrees){Angle=degrees;turnPair.gameObject.SetActive(true);cast.Turn(degrees);Front.SetPaper(snapshot,uv,degrees,false);Back.material=StudioArt.Cut;Back.SetPaper(Texture,parts["paper"].UV,degrees,true);Order(turnPair,degrees);}
  public void EndTurn(){turnPair.gameObject.SetActive(false);Angle=360;}
  public void CaptureMode(bool value){rings.gameObject.SetActive(!value);}
  public void SetOpen(){SetFlight(1);SetCover(360);EndTurn();}
  void Arrange(RectTransform page){
   Move(page,"settings heading",new Vector2(0,273),new Vector2(440,60),32);
   Move(page,"settings-back",new Vector2(-155,318),new Vector2(110,42),18);
   var back=page.Find("settings-back");foreach(var im in back.GetComponentsInChildren<Image>())if(im.transform!=back.transform)im.rectTransform.anchoredPosition=new Vector2(-43,0);
   Move(page,"settings-close",new Vector2(219,318),new Vector2(31,31));
   foreach(string id in new[]{"display","audio","reading"})Move(page,"tab-"+id,new Vector2(id=="display"?-150:id=="audio"?0:150,385),new Vector2(120,40),21);
   var audio=page.Find("audio settings");var reading=page.Find("reading settings");var display=page.Find("display settings");
   CompactSlider(audio,"music",145);CompactSlider(audio,"effects",15);CompactSlider(reading,"textSpeed",145);
   foreach(var im in audio.GetComponentsInChildren<Image>())if(im.name.Contains("Music")){im.rectTransform.anchoredPosition=new Vector2(-194,145);im.rectTransform.sizeDelta=new Vector2(25,25);}
   Move(audio,"audio hint",new Vector2(0,paused?-154:-210),new Vector2(420,85),18);
   Move(reading,"reading hint",new Vector2(0,-75),new Vector2(440,150),18);
   Move(display,"fullscreen label",new Vector2(0,145),new Vector2(400,40),22);display.Find("fullscreen label").GetComponent<Text>().alignment=TextAnchor.MiddleCenter;
   Move(display,"fullscreen",new Vector2(0,85),new Vector2(360,55),22);
   Move(display,"reduce label",new Vector2(0,-10),new Vector2(420,40),22);display.Find("reduce label").GetComponent<Text>().alignment=TextAnchor.MiddleCenter;
   Move(display,"reduce-motion",new Vector2(0,-70),new Vector2(360,55),22);
   Move(page,"settings save notice",new Vector2(0,-315),new Vector2(450,35),16);
  }
  void CompactSlider(Transform parent,string id,float y){Move(parent,id+" label",new Vector2(-15,y),new Vector2(300,40),22);var label=parent.Find(id+" label").GetComponent<Text>();label.alignment=TextAnchor.MiddleLeft;Move(parent,id+" slider",new Vector2(-15,y-51),new Vector2(345,54));Move(parent.Find(id+" slider"),"track",Vector2.zero,new Vector2(345,5));Move(parent.Find(id+" slider"),"slider hit area",Vector2.zero,new Vector2(345,54));Move(parent,id+" percent",new Vector2(210,y-51),new Vector2(82,40),20);}
  static void Move(Transform parent,string name,Vector2 pos,Vector2 size,int font=0){var child=parent.Find(name);if(child==null)return;var rt=child.GetComponent<RectTransform>();rt.anchoredPosition=pos;rt.sizeDelta=size;if(font>0){var t=child.GetComponent<Text>()??child.GetComponentInChildren<Text>();if(t!=null){t.fontSize=font;t.rectTransform.sizeDelta=size;}}}
  void BuildHomeGhost(){
   var root=GameArt.Rect("Home labels during seamless book flight",transform,Vector2.zero,new Vector2(1600,900));homeGhost=root.gameObject.AddComponent<CanvasGroup>();homeGhost.blocksRaycasts=homeGhost.interactable=false;
   foreach(string key in new[]{"start","settings","quit"})if(GameShell.Instance.Buttons.TryGetValue(key,out var button)){var original=button.GetComponentInChildren<Text>();var text=Instantiate(original,root);text.rectTransform.anchoredPosition=((RectTransform)button.transform).anchoredPosition;text.raycastTarget=false;}
   // The fixed digits belong to the baked watch in DeskScatter only.
   if(GameShell.Instance.Layout!=null)return;
   const float scale=1600f/1840f;var digits=GameArt.Rect("Continuous local watch during flight",transform,new Vector2((1184-920)*scale,(517.5f-777)*scale),new Vector2(68,24)*scale);liveWatch=digits;liveWatchHome=digits.anchoredPosition;digits.localEulerAngles=new Vector3(0,0,-20);var patch=digits.gameObject.AddComponent<Image>();patch.color=GameArt.Hex("6A4960");patch.raycastTarget=false;var label=GameArt.Text("Local time",digits,"",Vector2.zero,new Vector2(68,27)*scale,21,GameArt.Hex("F9E0D8"));label.fontStyle=FontStyle.Bold;var clock=digits.gameObject.AddComponent<DeskClock>();clock.label=label;clock.Refresh();
  }
  void OnDestroy(){if(focus!=null)Destroy(focus);if(bookExtract!=null)Destroy(bookExtract);}
 }

 internal sealed class LeafShadow : MaskableGraphic {
  float phase;
  public void Turn(float angle){phase=angle*Mathf.Deg2Rad;SetVerticesDirty();}
  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   if(phase>=Mathf.PI)return;
   var r=rectTransform.rect;
   float strength=Mathf.Sin(phase)*.20f;
   float edge=Mathf.Clamp01(Mathf.Cos(phase)*.90f+.06f);
   for(int i=0;i<=32;i++){
    float u=i/32f;
    float a=strength*Mathf.Exp(-Mathf.Abs(u-edge)*5);
    float x=r.xMin+u*r.width;
    var c=new Color(.31f,.15f,.23f,a);
    mesh.AddVert(new Vector3(x,r.yMin),c,Vector2.zero);
    mesh.AddVert(new Vector3(x,r.yMax),c,Vector2.zero);
    if(i==0)continue;
    int n=i*2;
    mesh.AddTriangle(n-2,n-1,n);mesh.AddTriangle(n,n-1,n+1);
   }
  }
 }
}
