using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Runtime reader only. All authoring lives in Tools/TitleDesk.
    public sealed class TitleDesk : MonoBehaviour {
        [Serializable] class LayoutFile { public int version; public Stage[] stages; }
        [Serializable] class Stage { public Item[] items; }
        [Serializable] class Item { public string id; public float x,y,w,angle; public bool hidden; }
        const float Scale=1600f/1840;
        static readonly string OverridePath=Path.Combine(Application.dataPath,"..","TitleDesk.json");
        static readonly string[] Args=Environment.GetCommandLineArgs();
        internal static bool Testing=>Array.Exists(Args,x=>x.StartsWith("-wanxi-title-test="));
        static bool Smoke=>Array.Exists(Args,x=>x=="-wanxi-story-test"||x=="-wanxi-six-test");
        // A fresh launch opens on the original desk. Story scenes can change it for this session.
        static int sessionStage = Before;
        internal static int Current {
            get {
                foreach(var arg in Args)
                    if(arg.StartsWith("-wanxi-title-test=")&&int.TryParse(arg.Substring(18),out var test))
                        return Mathf.Clamp(test,0,2);
                return sessionStage;
            }
        }
        // Preserve the original painted home screen until this particular layout is edited.
        internal static bool UseLayers {
            get {
                if(DemoChapterFlow.UseLegacyValidation||Smoke)return false;
                if(Current!=Before)return true;
                if(!File.Exists(OverridePath))return false;
                var saved=ReadLayout(Resources.Load<TitleCatalog>("GameConfig/TitleCatalog")).stages[Before];
                var original=JsonUtility.FromJson<LayoutFile>(Resources.Load<TextAsset>("GameConfig/TitleDesk").text);
                return JsonUtility.ToJson(saved)!=JsonUtility.ToJson(original.stages[Before]);
            }
        }
        // A chapter entry represents its opening state. Chapter six stays solo until the reunion ending.
        internal const int Before=0, Together=1, Solo=2;
        public static void Visit(string id) {
            switch(id) {
                case "daily":case "conflict":case "argument": SetStage(Together);break;
                case "growth":case "reunion": SetStage(Solo);break;
                default: SetStage(Before);break;
            }
        }
        internal static void FinishStory()=>SetStage(Before);
        static void SetStage(int stage) {
            if(DemoChapterFlow.UseLegacyValidation||Testing)return;
            sessionStage = stage;
        }
        static LayoutFile ReadLayout(TitleCatalog art) {
            if(File.Exists(OverridePath))try{
                if(new FileInfo(OverridePath).Length>1024*1024)throw new InvalidDataException();
                var data=JsonUtility.FromJson<LayoutFile>(File.ReadAllText(OverridePath));
                if(data==null||data.stages==null)throw new InvalidDataException();
                if(data.version==1&&data.stages.Length==4){
                    data.stages=new[]{data.stages[1],data.stages[2],data.stages[0]};
                    foreach(var stage in data.stages)
                        if(stage?.items!=null)stage.items=Array.FindAll(stage.items,item=>item!=null&&art.Find(item.id)!=null);
                }else if(data.version!=2||data.stages.Length!=3)throw new InvalidDataException();
                foreach(var stage in data.stages){
                    if(stage==null||stage.items==null||stage.items.Length>80)throw new InvalidDataException();
                    foreach(var item in stage.items)
                        if(item==null||item.id=="logo"||art.Find(item.id)==null||!(item.w>=24&&item.w<=3000&&
                           Mathf.Abs(item.x)<=3400&&Mathf.Abs(item.y)<=3000&&Mathf.Abs(item.angle)<=360))
                            throw new InvalidDataException();
                }
                // Upgrade only the previous built-in pose. Keep custom pen placements.
                for(int i=Before;i<=Together;i++)
                    foreach(var item in data.stages[i].items)
                        if(item.id=="stylus"&&item.x==610&&item.y==551&&item.w==334&&item.angle==103){
                            item.x=689;item.y=509;item.w=278;item.angle=-74;
                        }
                return data;
            }catch(Exception ex){Debug.LogWarning("Invalid TitleDesk.json. Loading built-in layouts. "+ex.Message);}
            return JsonUtility.FromJson<LayoutFile>(Resources.Load<TextAsset>("GameConfig/TitleDesk").text);
        }
        public Vector2 NotebookPosition {get;private set;}=new Vector2(-560,362);
        public bool Focused=>selected!=null;
        readonly List<CanvasGroup> groups=new List<CanvasGroup>();
        Material paperEdge,watchTrim;
        RectTransform selected;
        Image wash;
        int order;
        CanvasGroup menu;
        RawImage logo;
        Vector2 origin;
        Quaternion rotation;
        DeskMotionSound motion;
        bool moving;

        public void Build(HomeDesk desk,RectTransform controls) {
            EscapeRouter.Register(this, EscapeRouter.FocusPriority, () => Focused, Close);
            var catalog=Resources.Load<TitleCatalog>("GameConfig/TitleCatalog");
            var stage=ReadLayout(catalog).stages[Current];
            menu=controls.GetComponent<CanvasGroup>();
            logo=desk.Background;
            motion=gameObject.AddComponent<DeskMotionSound>();
            motion.Build();
            paperEdge=new Material(Resources.Load<Shader>("HomeLayout/PaperEdge"));
            watchTrim=new Material(Resources.Load<Shader>("HomeLayout/DeskHover"));
            desk.ClockGroup.gameObject.SetActive(false);
            desk.Painting.SetFloat("_TitleOnly",1);
            foreach(var item in stage.items) {
                if(item.hidden)continue;
                var tex=catalog.Find(item.id);
                bool watch=item.id=="watch";
                var pos=new Vector2(item.x-920,517.5f-item.y)*Scale;
                var size=new Vector2(item.w,item.w*(watch?1014f/204:tex.height/(float)tex.width))*Scale;
                bool pouch=item.id=="makeup";
                if(pouch){
                    float factor=item.w/717f;
                    size=new Vector2(660,265)*(factor*Scale);
                    pos+=(Vector2)(Quaternion.Euler(0,0,5-item.angle)*new Vector3(-33,-114.5f,0))*(factor*Scale);
                }
                var anchor=GameArt.Rect("Title "+item.id,transform,pos,size);
                anchor.localEulerAngles=Vector3.back*(pouch?item.angle-5:item.angle);
                groups.Add(anchor.gameObject.AddComponent<CanvasGroup>());
                var rt=GameArt.Rect("Lift",anchor,Vector2.zero,size);
                RawImage Layer(string name,Vector2 offset){
                    var layer=GameArt.Rect(name,rt,offset,size).gameObject;
                    if(pouch)return layer.AddComponent<TitlePouch>();
                    return layer.AddComponent<RawImage>();
                }
                var shadow=Layer("Shadow",new Vector2(-5,-8));
                var image=Layer("Artwork",Vector2.zero);
                image.texture=shadow.texture=tex;
                shadow.color=new Color(.28f,.23f,.42f,.16f);
                shadow.raycastTarget=false;
                bool photo=item.id.EndsWith("-photo");
                if(photo||item.id=="lily-paper")image.material=paperEdge;
                if(watch){
                    image.uvRect=shadow.uvRect=new Rect(0,0,.6f,1);
                    image.material=shadow.material=watchTrim;
                    var patch=GameArt.Rect("Time",rt,new Vector2(-.042f,.49f)*size.x,new Vector2(.63f,.235f)*size.x);
                    var face=patch.gameObject.AddComponent<Image>();
                    face.color=GameArt.Hex("69485E");face.raycastTarget=false;
                    var clock=patch.gameObject.AddComponent<DeskClock>();
                    clock.label=GameArt.Text("Live digits",patch,"",Vector2.zero,patch.sizeDelta,Mathf.Max(6,(int)(size.x*.18f)),GameArt.Hex("FFF0E1"));
                    clock.label.fontStyle=FontStyle.Bold;clock.Refresh();
                }
                image.raycastTarget=photo||watch||item.id=="lily-paper"||item.id=="sketchbook";
                if(!image.raycastTarget)continue;
                if(item.id=="sketchbook")NotebookPosition=pos;
                var hover=image.gameObject.AddComponent<TitleLift>();
                hover.Owner=this;
                hover.Activate=()=>{
                    if(!GameShell.Instance.Ready)return;
                    if(item.id=="sketchbook")GameShell.Instance.Push("Settings");
                    else Inspect(anchor);
                };
            }
            desk.Background.transform.SetAsLastSibling();
            controls.SetAsLastSibling();
            Debug.Log($"WANXI_TITLE_STAGE {Current} {groups.Count}");
        }
        public void Arrive(float time){
            for(int i=0;i<groups.Count;i++)
                groups[i].alpha=Mathf.SmoothStep(0,1,(time-.38f*i/Mathf.Max(1,groups.Count))/.43f);
        }
        void Inspect(RectTransform anchor){
            if(Focused)return;
            selected=anchor;
            menu.blocksRaycasts=false;
            order=anchor.GetSiblingIndex();
            origin=anchor.anchoredPosition;rotation=anchor.localRotation;
            wash=StoryArt.Hit("Return from title close-up",transform,Vector2.zero,new Vector2(1600,900));
            wash.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            anchor.SetAsLastSibling();
            anchor.GetComponent<CanvasGroup>().blocksRaycasts=false;
            StartCoroutine(Fly(false));
        }
        IEnumerator Fly(bool back){
            moving=true;
            motion.Play(back);
            float duration=GameSettings.Duration(.55f);
            float zoom=Mathf.Min(880/selected.sizeDelta.x,630/selected.sizeDelta.y);
            for(float age=0;;age+=Time.unscaledDeltaTime){
                float t=Mathf.SmoothStep(0,1,age/duration);
                float p=back?1-t:t;
                menu.alpha=1-p;
                logo.color=new Color(1,1,1,1-p);
                wash.color=new Color(.99f,.914f,.886f,.97f*p);
                selected.anchoredPosition=Vector2.Lerp(origin,Vector2.zero,p);
                selected.localScale=Vector3.one*Mathf.Lerp(1,zoom,p);
                selected.localRotation=Quaternion.Slerp(rotation,Quaternion.identity,p);
                if(t>=1)break;
                yield return null;
            }
            if(back){
                selected.GetComponent<CanvasGroup>().blocksRaycasts=true;
                selected.SetSiblingIndex(order);
                Destroy(wash.gameObject);selected=null;
                menu.blocksRaycasts=true;
            }
            moving=false;
        }
        void Close(){if(!moving&&Focused)StartCoroutine(Fly(true));}

        void OnDestroy(){Destroy(paperEdge);Destroy(watchTrim);}
    }

    internal sealed class TitleLift:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerClickHandler {
        internal Action Activate;
        public void OnPointerClick(PointerEventData e){
            if(e.button==PointerEventData.InputButton.Left)Activate?.Invoke();
        }
        public TitleDesk Owner;
        bool over;
        public void OnPointerEnter(PointerEventData e)=>over=true;
        public void OnPointerExit(PointerEventData e)=>over=false;
        void OnDisable(){over=false;}
        void Update(){
            var rt=(RectTransform)transform.parent;
            bool active=over&&!Owner.Focused&&GameShell.Instance.Ready&&!GameSettings.Data.reduceMotion;
            Vector2 mouse=Vector2.zero;
            if(active)RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,Input.mousePosition,GetComponentInParent<Canvas>().worldCamera,out mouse);
            var tilt=Vector2.ClampMagnitude(mouse/(rt.sizeDelta*.5f),1);
            float t=1-Mathf.Exp(-16*Time.unscaledDeltaTime);
            rt.localRotation=Quaternion.Slerp(rt.localRotation,Quaternion.Euler(-tilt.y*9,tilt.x*9,-tilt.x*2),t);
            rt.localScale=Vector3.Lerp(rt.localScale,Vector3.one*(active?1.04f:1),t);
            rt.anchoredPosition=Vector2.Lerp(rt.anchoredPosition,Vector2.up*(active?7:0),t);
        }
    }
}
