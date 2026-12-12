using System;
using System.Collections.Generic;
using Ink.Runtime;
using Ink.UnityIntegration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wanxi.Demo;
using Wanxi.Game;
using UnityEngine.SceneManagement;

namespace Wanxi.Flowers {
    [Serializable] public sealed class FlowerInfo { public string id, name, meaning, note, color; }
    [Serializable] public sealed class FlowerCatalog { public FlowerInfo[] flowers; }

    public sealed class FlowerShop : MonoBehaviour {
        public static FlowerShop Instance { get; private set; }
        public string Stage { get; private set; } = "title";
        public bool Busy { get; private set; }
        public bool Paused { get; private set; }
        public bool Testing { get; private set; }
        public int Hovered { get; private set; } = -1;
        public float WrapProgress { get; private set; }
        public int CompletedWraps { get; private set; }
        public FlowerInfo[] Catalog { get; private set; }
        public readonly List<int> Selection = new List<int>();
        public readonly List<string> Events = new List<string>();
        public string VisibleMeaning => meaning.text;
        public string Caption => caption.text;
        public int LiveTweens => LeanTween.tweensRunning;
        public Vector2 DropScreen => ToScreen(new Vector2(485,40));
        public Vector2 RibbonStartScreen => ToScreen(new Vector2(-235,-135));
        public Vector2 RibbonEndScreen => ToScreen(new Vector2(235,-135));
        public Texture2D FlowerTexture(int i) => textures[i];

        static readonly Color Paper=Hex("FBE9E3"), Ink=Hex("36577C"), Muted=Hex("8B7587");
        static readonly Color Accent=Hex("B18099"), Light=Hex("FBE9E3"), Coral=Hex("D897A9");
        Font font, serif;
        Sprite circle;
        Canvas canvas;
        RectTransform root, world, shelf, bouquet, stemLayer, paperLayer, actors, foldLeft, foldRight, ribbon, ribbonKnob;
        CanvasGroup shelfFade, flowerHintFade, titleFade, footerFade;
        GameObject titlePanel, pausePanel, selectionPanel, wrapPanel, nextButton, endActions;
        Text caption, hint, chapter, count, meaning, flowerName, flowerNote, soundLabel, phaseLabel;
        RectTransform[] shelfFlower, shelfPots;
        Texture2D[] textures;
        readonly List<RectTransform> bouquetStems=new List<RectTransform>();
        readonly List<GameObject> selectionChips=new List<GameObject>();
        readonly Dictionary<string,FlowerHotspot> hotspots=new Dictionary<string,FlowerHotspot>();
        readonly List<RaycastResult> raycasts=new List<RaycastResult>();
        FlowerHotspot hover, pressed;
        RectTransform floating;
        Vector2 pointerStart, lastPointer;
        bool dragging, wrapping;
        int dragFlower=-1;
        Story story;
        FlowerPuppet wan, xi;
        WanxiSound sound;
        float ambientTime;
        TemplateStoryView storyView;
        RawImage sceneBackground, counterBackground;
        public bool TextReady => storyView == null || storyView.Done;

        void Awake() {
            Instance=this;
            Testing=GameSettings.Testing; GameSettings.Load();
            Application.targetFrameRate=60; Application.runInBackground=Testing;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},30);
            serif=Font.CreateDynamicFontFromOSFont(new[]{"SimSun","Microsoft YaHei","Georgia"},40);
            Catalog=JsonUtility.FromJson<FlowerCatalog>(Resources.Load<TextAsset>("Flowers/catalog").text).flowers;
            textures=new Texture2D[Catalog.Length];
            for(int i=0;i<Catalog.Length;i++) {
                textures[i]=Resources.Load<Texture2D>("Flowers/"+Catalog[i].id);
                if(textures[i]==null) throw new InvalidOperationException("Missing generated flower: "+Catalog[i].id);
            }
            circle=Circle(); LeanTween.init(1500);
            sound=gameObject.AddComponent<WanxiSound>(); sound.Initialize(!Testing); sound.MusicVolume=GameSettings.Data.music; sound.EffectsVolume=GameSettings.Data.effects; sound.Mood("roof","stay");
            storyView=gameObject.AddComponent<TemplateStoryView>();
            BuildStage(); Begin();
        }

        void BuildStage() {
            Camera.main.backgroundColor=Paper;
            var c=new GameObject("Flower chapter canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=c.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
            var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            root=Rect("Book",c.transform,Vector2.zero,new Vector2(1600,900));
            sceneBackground=GameArt.Picture("Painted flower shop",root,"shop",Vector2.zero,new Vector2(1600,900));
            counterBackground=GameArt.Picture("Painted story corner",root,"counter",Vector2.zero,new Vector2(1600,900));counterBackground.color=new Color(1,1,1,0);
            GameArt.Picture("Chapter header paper",root,"ui-kit",new Vector2(-480,382),new Vector2(560,100),GameArt.Cell(1,0));
            chapter=Label("chapter",root,"02  /  A Little Closer",new Vector2(-480,379),new Vector2(470,45),28,Ink,TextAnchor.MiddleLeft,serif);
            MakeButton("sound",root,"Sound On",new Vector2(555,391),new Vector2(125,45),ToggleSound,17,true);
            soundLabel=hotspots["sound"].GetComponentInChildren<Text>();
            MakeButton("pause",root,"Pause",new Vector2(695,391),new Vector2(95,45),()=>SetPaused(!Paused),17,true);
            world=Rect("Flower shop stage",root,Vector2.zero,new Vector2(1440,630));
            shelf=Rect("Shelf",world,new Vector2(-280,0),new Vector2(920,610));shelfFade=shelf.gameObject.AddComponent<CanvasGroup>();
            shelfFlower=new RectTransform[6];shelfPots=new RectTransform[6];for(int i=0;i<6;i++)BuildFlowerShelf(i);
            Rect("right divider",world,Vector2.zero,Vector2.one);Rect("bouquet halo",world,Vector2.zero,Vector2.one);
            var info=Rect("Flower meaning",world,new Vector2(490,242),new Vector2(430,150));flowerHintFade=info.gameObject.AddComponent<CanvasGroup>();
            GameArt.Picture("Flower meaning paper",info,"ui-kit",Vector2.zero,new Vector2(470,170),GameArt.Cell(1,0));
            flowerName=Label("flower name",info,"Take Your Pick",new Vector2(0,35),new Vector2(420,45),28,Ink,TextAnchor.MiddleCenter,serif);
            meaning=Label("flower meaning",info,"Hover over a flower to see what it means",new Vector2(0,-7),new Vector2(400,35),18,Accent);
            flowerNote=Label("flower note",info,"",new Vector2(0,-42),new Vector2(410,30),16,Muted);
            bouquet=Rect("Your bouquet",world,new Vector2(490,12),new Vector2(360,350));
            paperLayer=Rect("Wrapping behind",bouquet,Vector2.zero,new Vector2(360,350));
            GameArt.Picture("Painted back wrapping",paperLayer,"wrapper",new Vector2(0,-40),new Vector2(260,260),new Rect(0,0,.5f,1));
            stemLayer=Rect("Stems",bouquet,Vector2.zero,new Vector2(350,350));
            foldLeft=Rect("Wrapping motion anchor",bouquet,Vector2.zero,Vector2.one);
            foldRight=GameArt.Picture("Painted front wrapping",bouquet,"wrapper",new Vector2(0,-131),new Vector2(220,144),new Rect(.5f,0,.5f,.6f)).rectTransform;
            GameArt.Picture("Count paper",world,"ui-kit",new Vector2(490,-180),new Vector2(440,50),GameArt.Cell(1,0));
            count=Label("selected count",world,"No flowers yet",new Vector2(490,-180),new Vector2(420,35),16,Ink);
            selectionPanel=Rect("Selection actions",world,Vector2.zero,new Vector2(1600,700)).gameObject;
            MakeButton("confirm",selectionPanel.transform,"These ones  →",new Vector2(490,-285),new Vector2(350,62),Confirm,23,true);
            MakeButton("clear",selectionPanel.transform,"Start over",new Vector2(490,-322),new Vector2(230,28),ClearSelection,15,false);
            actors=Rect("Illustrated actors",world,Vector2.zero,new Vector2(800,500));wan=new FlowerPuppet(this,actors,false,new Vector2(-160,-100));xi=new FlowerPuppet(this,actors,true,new Vector2(160,-100));actors.gameObject.SetActive(false);
            wrapPanel=Rect("Ribbon gesture",world,Vector2.zero,new Vector2(800,400)).gameObject;
            GameArt.Picture("Wrapping header",wrapPanel.transform,"ui-kit",new Vector2(0,245),new Vector2(710,94),GameArt.Cell(1,0));
            Label("ribbon label",wrapPanel.transform,"Tie the bouquet",new Vector2(0,245),new Vector2(650,50),29,Ink,TextAnchor.MiddleCenter,serif);
            GameArt.Picture("Ribbon guide",wrapPanel.transform,"ui-kit",new Vector2(0,-135),new Vector2(510,55),GameArt.Cell(2,0));
            GameArt.Picture("Ribbon end flower",wrapPanel.transform,"ui-kit",new Vector2(235,-135),new Vector2(45,45),GameArt.Cell(0,1));
            ribbon=Rect("ribbon fill",wrapPanel.transform,new Vector2(-235,-135),new Vector2(1,20));ribbon.pivot=new Vector2(0,.5f);
            var strand=GameArt.Picture("Ribbon strand",ribbon,"ui-kit",Vector2.zero,Vector2.zero,GameArt.Cell(2,1)).rectTransform;strand.anchorMin=Vector2.zero;strand.anchorMax=Vector2.one;strand.sizeDelta=Vector2.zero;
            ribbonKnob=Rect("ribbon knot",wrapPanel.transform,new Vector2(-235,-135),new Vector2(60,60));GameArt.Picture("Ribbon thumb",ribbonKnob,"ui-kit",Vector2.zero,new Vector2(60,60),GameArt.Cell(0,1));Hotspot("ribbon",ribbonKnob,Vector2.zero,new Vector2(90,90),null);wrapPanel.SetActive(false);
            var footer=Rect("Narration",root,new Vector2(0,-392),new Vector2(1480,114));footerFade=footer.gameObject.AddComponent<CanvasGroup>();
            GameArt.Picture("Painted dialogue paper",footer,"ui-kit",new Vector2(0,0),new Vector2(1530,130),GameArt.Cell(1,0));
            caption=Label("story text",footer,"",new Vector2(-55,15),new Vector2(1230,54),24,Ink,TextAnchor.MiddleCenter,serif);
            hint=Label("gesture hint",footer,"",new Vector2(0,-29),new Vector2(1240,30),15,Muted);
            phaseLabel=Label("phase",root,"",new Vector2(-650,-420),new Vector2(130,28),12,Muted,TextAnchor.MiddleLeft);
            nextButton=MakeButton("next",footer,"Continue  →",new Vector2(640,15),new Vector2(150,47),Advance,19,true).gameObject;
            endActions=Rect("End actions",root,new Vector2(0,-391),new Vector2(1000,80)).gameObject;
            MakeButton("again",endActions.transform,"Pick another",new Vector2(-155,-8),new Vector2(250,55),Begin,21,true);
            MakeButton("endhome",endActions.transform,"Title screen",new Vector2(155,-8),new Vector2(250,55),ShowTitle,21,true);endActions.SetActive(false);
            titlePanel=Rect("Unused chapter cover",root,Vector2.zero,Vector2.one).gameObject;titleFade=titlePanel.AddComponent<CanvasGroup>();titlePanel.SetActive(false);
            BuildPause();if(FindObjectOfType<EventSystem>()==null)new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
        }
        void BuildFlowerShelf(int i) {
            float x=(i%3-1)*280,y=i<3?175:-120;
            var window=Rect("Flower clipping window",shelf,new Vector2(x,y+10),new Vector2(230,250));var mask=window.gameObject.AddComponent<RectMask2D>();mask.padding=new Vector4(0,55,0,0);
            shelfFlower[i]=Rect("Growing stems "+Catalog[i].id,window,new Vector2(0,-10),new Vector2(210,240));
            var rear=FlowerImage("second stem",shelfFlower[i],i,new Vector2(-25,0),220);rear.localEulerAngles=new Vector3(0,0,11);
            FlowerImage("flower "+Catalog[i].name,shelfFlower[i],i,new Vector2(18,12),236).localEulerAngles=new Vector3(0,0,-6);
            shelfPots[i]=Rect("bucket "+Catalog[i].id,shelf,new Vector2(x,y-103),new Vector2(112,72));
            GameArt.Picture("Flower tag",shelf,"ui-kit",new Vector2(x,y-129),new Vector2(180,45),GameArt.Cell(1,0));
            Label("flower label",shelf,Catalog[i].name,new Vector2(x,y-129),new Vector2(170,30),18,Ink);
            Hotspot("flower"+i,shelf,new Vector2(x,y-12),new Vector2(236,250),null,i);
        }
        void BuildPause() {
            pausePanel=Rect("Pause",root,Vector2.zero,new Vector2(1600,900)).gameObject;
            GameArt.Picture("Painted pause notebook",pausePanel.transform,"settings",Vector2.zero,new Vector2(1600,900));
            Label("pause title",pausePanel.transform,"The flowers can wait.",new Vector2(0,220),new Vector2(1000,70),38,Ink,TextAnchor.MiddleCenter,serif);
            MakeButton("resume",pausePanel.transform,"Keep picking",new Vector2(0,85),new Vector2(370,65),()=>SetPaused(false),26,true);
            MakeButton("restart",pausePanel.transform,"Restart chapter",new Vector2(0,-10),new Vector2(370,65),Begin,23,true);
            MakeButton("home",pausePanel.transform,"Title screen",new Vector2(0,-105),new Vector2(370,65),ShowTitle,23,true);
            MakeButton("quit",pausePanel.transform,"Quit",new Vector2(0,-200),new Vector2(370,65),()=>Application.Quit(),22,true);
            pausePanel.SetActive(false);
        }

        public void Begin() {
            ResetStage(); titlePanel.SetActive(false); Stage="arrival";
            var ink=Resources.Load<InkFile>("Story/FlowerShop");
            if(ink==null || !ink.isCompiled) throw new InvalidOperationException("Official Ink story did not compile.");
            story=new Story(ink.storyJson); story.onError+=(m,t)=>Debug.LogError("Ink: "+m);
            Events.Clear(); CompletedWraps=0; Advance();
        }
        public void ShowTitle() {Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
        void ResetStage() {
            Time.timeScale=1; Paused=false; Busy=false;
            LeanTween.cancelAll(); CancelDrag();
            counterBackground.color=new Color(1,1,1,0);world.Find("Count paper").gameObject.SetActive(true);
            pausePanel.SetActive(false); Selection.Clear(); ClearStems(); RebuildChips();
            chapter.text="02  /  A Little Closer";
            shelfFade.alpha=1; shelf.anchoredPosition=new Vector2(-280,0); shelf.localScale=Vector3.one;
            world.Find("right divider").gameObject.SetActive(true); world.Find("bouquet halo").gameObject.SetActive(true);
            flowerHintFade.gameObject.SetActive(true); selectionPanel.SetActive(false); wrapPanel.SetActive(false);
            nextButton.SetActive(false); endActions.SetActive(false); actors.gameObject.SetActive(false);
            bouquet.gameObject.SetActive(true); bouquet.anchoredPosition=new Vector2(490,12); bouquet.localScale=Vector3.one; bouquet.localEulerAngles=Vector3.zero;
            count.gameObject.SetActive(true); count.text="No flowers yet"; caption.gameObject.SetActive(true); hint.gameObject.SetActive(true);
            wan.root.anchoredPosition=new Vector2(-160,-100); xi.root.anchoredPosition=new Vector2(160,-100);
            wan.Pose(0); xi.Pose(0); wan.Blush(0); xi.Blush(0); ApplyWrap(0); Hovered=-1; SetHover(null);
            flowerName.text="Take your time. Let the flowers speak."; meaning.text="Hover to see what each flower means"; flowerNote.text="";
        }

        public void Advance() {
            if(Paused||Busy||story==null||!story.canContinue) return;
            if(!storyView.Done){storyView.FinishTypewriter();return;}
            string line=story.Continue().Trim(), stage="";
            foreach(var tag in story.currentTags) if(tag.StartsWith("stage:")) stage=tag.Substring(6).Trim();
            Stage=stage; Events.Add("stage:"+stage); storyView.Show(caption,line);
            phaseLabel.text=stage=="pick"?"01 / Pick":stage=="wrap"?"03 / Wrap":stage=="end"?"03 / Done":"02 / Closer";
            nextButton.SetActive(stage!="pick"&&stage!="wrap"&&stage!="end");
            hint.text=stage=="pick"?"Hover for meanings. Click or drag to pick up to five stems. Repeats are welcome.":stage=="wrap"?"Drag the ribbon from the left dot to the right.":"Click Continue or press Space";
            if(stage=="arrival") {
                selectionPanel.SetActive(false); nextButton.SetActive(true); phaseLabel.text="00 / Arrive";
            } else if(stage=="pick") {
                selectionPanel.SetActive(true); TweenPulse(shelf.gameObject); count.text="Pick up to five stems";
            } else if(stage=="dialogue") {
                EnterCounter();
            } else if(stage=="closer") {
                LinkedNear();
            } else if(stage=="joke") {
                sound.Nearness(.9f); TweenPulse(xi.head.gameObject);
            } else if(stage=="blush") {
                LeanTween.value(gameObject,0,1,.7f).setOnUpdate(v=>{wan.Blush(v); wan.head.localEulerAngles=new Vector3(0,0,-v*1.2f);});
            } else if(stage=="wrap") {
                wrapPanel.SetActive(true); bouquet.anchoredPosition=new Vector2(0,10); bouquet.localScale=Vector3.one*1.1f;
                actors.gameObject.SetActive(true); ApplyWrap(0); nextButton.SetActive(false);
            } else if(stage=="end") {
                wrapPanel.SetActive(false); actors.gameObject.SetActive(true); endActions.SetActive(true);
                caption.gameObject.SetActive(false); hint.gameObject.SetActive(false);
                chapter.text="02  /  Homeward";
                bouquet.SetAsLastSibling(); bouquet.anchoredPosition=new Vector2(0,-90); bouquet.localScale=Vector3.one*.72f;
                ShowBow();
                Label("end message",world,"We picked these together.",new Vector2(0,240),new Vector2(1000,60),34,Ink,TextAnchor.MiddleCenter,serif).gameObject.AddComponent<FlowerEndLabel>();
                LinkedNear();
            }
            Busy=true; LeanTween.delayedCall(gameObject,.55f,()=>Busy=false);
        }
        void EnterCounter() {
            LeanTween.value(gameObject,0,1,GameSettings.Duration(.65f)).setOnUpdate(v=>counterBackground.color=new Color(1,1,1,v));
            world.Find("Count paper").gameObject.SetActive(false);
            world.Find("right divider").gameObject.SetActive(false); world.Find("bouquet halo").gameObject.SetActive(false);
            selectionPanel.SetActive(false); flowerHintFade.gameObject.SetActive(false); count.gameObject.SetActive(false);
            foreach(var g in selectionChips) g.SetActive(false);
            LeanTween.alphaCanvas(shelfFade,0,GameSettings.Duration(.6f));
            LeanTween.move(shelf,new Vector3(-510,0,0),GameSettings.Duration(.65f)).setEaseInOutCubic();
            actors.gameObject.SetActive(true); bouquet.anchoredPosition=new Vector2(0,-35); bouquet.localScale=Vector3.one*.8f;
            LeanTween.value(gameObject,0,1,GameSettings.Duration(.65f)).setOnUpdate(v=>{
                actors.localScale=Vector3.one*Mathf.Lerp(.92f,1,v);
                wan.root.anchoredPosition=new Vector2(Mathf.Lerp(-290,-180,v),-100);
                xi.root.anchoredPosition=new Vector2(Mathf.Lerp(290,180,v),-100);
            });
            foreach(var go in world.GetComponentsInChildren<FlowerEndLabel>(true)) Destroy(go.gameObject);
        }
        void LinkedNear() {
            float finalDistance=Stage=="end"?160:118;
            LeanTween.value(gameObject,0,1,GameSettings.Duration(.75f)).setEaseInOutCubic().setOnUpdate(v=>{
                wan.root.anchoredPosition=new Vector2(Mathf.Lerp(-180,-finalDistance,v),-100+Mathf.Sin(v*Mathf.PI)*4);
                xi.root.anchoredPosition=new Vector2(Mathf.Lerp(180,finalDistance,v),-100+Mathf.Sin(v*Mathf.PI)*4);
                wan.Pose(v); xi.Pose(v); bouquet.localEulerAngles=new Vector3(0,0,Mathf.Sin(v*Mathf.PI)*4);
            });
        }

        public void Confirm() {
            if(Stage!="pick"||Busy) return;
            if(Selection.Count==0) { hint.text="Pick a flower first."; TweenPulse(count.gameObject); return; }
            Advance();
        }
        public void ClearSelection() {
            if(Stage!="pick"||Busy) return;
            Selection.Clear(); ClearStems(); RebuildChips(); count.text="No flowers yet"; Events.Add("clear");
        }
        void AddFlower(int index, Vector2 from) {
            if(Stage!="pick"||Busy) return;
            if(Selection.Count>=5) { hint.text="Five stems already! Click × to swap one out."; TweenPulse(count.gameObject); return; }
            Selection.Add(index); Events.Add("select:"+Catalog[index].id);
            var stem=FlowerImage("chosen "+Catalog[index].id,stemLayer,index,Vector2.zero,280);
            stem.anchoredPosition=stemLayer.InverseTransformPoint(root.TransformPoint(from));
            bouquetStems.Add(stem); Reflow(true); RebuildChips();
            count.text="Selected: "+Selection.Count+" / 5 stems";
            Busy=true; LeanTween.delayedCall(gameObject,.56f,()=>Busy=false); sound.Paper();
            hint.text=Selection.Count==1?"Add another flower, or wrap the bouquet now.":"They look lovely together.";
        }
        void RemoveFlower(int slot) {
            if(Stage!="pick"||Busy||slot<0||slot>=Selection.Count) return;
            Events.Add("remove:"+Catalog[Selection[slot]].id); Selection.RemoveAt(slot);
            LeanTween.cancel(bouquetStems[slot].gameObject); Destroy(bouquetStems[slot].gameObject); bouquetStems.RemoveAt(slot);
            Reflow(false); RebuildChips(); count.text=Selection.Count==0?"No flowers yet":"Selected: "+Selection.Count+" / 5 stems";
            sound.Paper();
        }
        void Reflow(bool arc) {
            for(int i=0;i<bouquetStems.Count;i++) {
                var s=bouquetStems[i]; LeanTween.cancel(s.gameObject);
                float x=(i-(bouquetStems.Count-1)*.5f)*31f;
                var to=new Vector2(x,30+((i%2)*12)); float angle=-x*.5f;
                var from=s.anchoredPosition; float initial=s.localEulerAngles.z;
                bool isNew=arc&&i==bouquetStems.Count-1&&!GameSettings.Data.reduceMotion;
                LeanTween.value(s.gameObject,0,1,GameSettings.Duration(isNew?.55f:.32f)).setEaseOutCubic().setOnUpdate(v=>{
                    s.anchoredPosition=Vector2.Lerp(from,to,v)+new Vector2(0,isNew?Mathf.Sin(v*Mathf.PI)*115:0);
                    s.localRotation=Quaternion.Euler(0,0,Mathf.LerpAngle(initial,angle,v));
                });
            }
            LeanTween.cancel(bouquet.gameObject); LeanTween.rotateZ(bouquet.gameObject,0,.45f).setEaseOutElastic();
        }
        void ClearStems() { foreach(var s in bouquetStems) {LeanTween.cancel(s.gameObject); Destroy(s.gameObject);} bouquetStems.Clear(); foreach(var go in world.GetComponentsInChildren<FlowerEndLabel>(true)) Destroy(go.gameObject); }
        void RebuildChips() {
            foreach(var g in selectionChips) {var h=g.GetComponent<FlowerHotspot>(); if(h!=null) hotspots.Remove(h.key); Destroy(g);}
            selectionChips.Clear();
            for(int i=0;i<Selection.Count;i++) {
                int slot=i;
                var b=MakeButton("remove"+i,selectionPanel.transform,Catalog[Selection[i]].name+" ×",new Vector2(490+(i-(Selection.Count-1)*.5f)*80,-228),new Vector2(76,30),()=>RemoveFlower(slot),13,false);
                selectionChips.Add(b.gameObject);
            }
        }

        void SetHover(FlowerHotspot target) {
            if(hover==target) return;
            if(hover!=null&&hover.flower>=0) {
                var rt=shelfFlower[hover.flower]; LeanTween.cancel(rt.gameObject); LeanTween.scale(rt,Vector3.one,.25f).setEaseOutCubic();
                LeanTween.rotateZ(rt.gameObject,0,.25f).setEaseOutCubic();
            }
            hover=target; Hovered=(target!=null&&Stage=="pick"&&!Paused)?target.flower:-1;
            if(Hovered>=0) {
                var f=Catalog[Hovered]; flowerName.text=f.name; meaning.text="Meaning · "+f.meaning; flowerNote.text=f.note;
                var rt=shelfFlower[Hovered]; LeanTween.scale(rt,Vector3.one*1.07f,.3f).setEaseOutBack();
                if(!GameSettings.Data.reduceMotion)LeanTween.rotateZ(rt.gameObject,3,.65f).setEaseInOutSine().setLoopPingPong();
                sound.Nearness(.25f);
            } else if(Stage=="pick"&&!dragging) {
                flowerName.text="Put your favorites together."; meaning.text="Hover for meanings. Click or drag to pick."; flowerNote.text="";
            }
        }

        public Vector2 ToScreen(Vector2 p) => RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,root.TransformPoint(p));
        Vector2 ToLocal(Vector2 screen) {RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,canvas.worldCamera,out var p); return p;}
        public Vector2 FlowerScreen(int i) => RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,shelfFlower[i].position+Vector3.zero);
        public Vector2 ButtonScreen(string key) => RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,hotspots[key].transform.position);
        FlowerHotspot Hit(Vector2 screen) {
            var data=new PointerEventData(EventSystem.current){position=screen}; raycasts.Clear(); EventSystem.current.RaycastAll(data,raycasts);
            foreach(var hit in raycasts) {
                var h=hit.gameObject.GetComponentInParent<FlowerHotspot>();
                if(h!=null) return h;
                // Every deliberate blocking surface consumes the pointer before objects behind it.
                if(hit.gameObject.name=="pause veil" || hit.gameObject.name=="cover paper") return null;
            }
            return null;
        }
        public void ScreenMove(Vector2 screen) {
            lastPointer=screen;
            if(wrapping&&!Paused) {ApplyWrap(Mathf.InverseLerp(-235,235,ToLocal(screen).x)); return;}
            if(dragging&&floating!=null&&!Paused) {floating.anchoredPosition=ToLocal(screen)+new Vector2(0,20); return;}
            SetHover(Hit(screen));
        }
        public void ScreenDown(Vector2 screen) {
            if(Busy&&!Paused) return;
            pressed=Hit(screen); pointerStart=screen;
            if(pressed==null) return;
            if(Paused&&!pressed.transform.IsChildOf(pausePanel.transform)) {pressed=null; return;}
            if(Stage=="pick"&&pressed.flower>=0&&!Paused) {
                dragFlower=pressed.flower; dragging=true;
                floating=FlowerImage("flower in hand",root,dragFlower,ToLocal(screen)+new Vector2(0,20),240);
                floating.GetComponent<RawImage>().color=new Color(1,1,1,.9f);
            } else if(Stage=="wrap"&&pressed.key=="ribbon"&&!Paused) {wrapping=true; Events.Add("wrap:start");}
        }
        public void ScreenUp(Vector2 screen) {
            if(Paused) {var h=Hit(screen); if(h!=null&&h==pressed) h.action?.Invoke(); pressed=null; return;}
            if(wrapping) {
                wrapping=false; if(WrapProgress>=.87f) FinishWrap();
                else {float v=WrapProgress; LeanTween.value(gameObject,v,0,.4f).setEaseOutCubic().setOnUpdate(ApplyWrap); Events.Add("wrap:return");}
                pressed=null; return;
            }
            if(dragging) {
                int f=dragFlower; var from=ToLocal(screen); bool click=Vector2.Distance(pointerStart,screen)<18;
                bool inside=RectTransformUtility.RectangleContainsScreenPoint(bouquet,screen,canvas.worldCamera);
                if(click||inside){CancelDrag();AddFlower(f,from);}
                else {
                    var returning=floating;floating=null;dragging=false;dragFlower=-1;pressed=null;
                    var end=ToLocal(FlowerScreen(f));var start=returning.anchoredPosition;
                    LeanTween.value(returning.gameObject,0,1,.42f).setEaseOutCubic().setOnUpdate(v=>{returning.anchoredPosition=Vector2.Lerp(start,end,v)+new Vector2(0,Mathf.Sin(v*Mathf.PI)*55);returning.localScale=Vector3.one*Mathf.Lerp(1,.8f,v);}).setOnComplete(()=>Destroy(returning.gameObject));
                    Events.Add("drop:return");sound.Paper();
                }
                return;
            }
            var target=Hit(screen); if(target!=null&&target==pressed) target.action?.Invoke(); pressed=null;
        }
        void CancelDrag() {if(floating!=null) Destroy(floating.gameObject); floating=null; dragging=false; dragFlower=-1; pressed=null; wrapping=false;}

        void ApplyWrap(float v) {
            WrapProgress=Mathf.Clamp01(v);
            if(ribbonKnob!=null) ribbonKnob.anchoredPosition=new Vector2(Mathf.Lerp(-235,235,WrapProgress),-135);
            if(ribbon!=null) ribbon.sizeDelta=new Vector2(Mathf.Max(1,470*WrapProgress),20);
            if(foldRight!=null) {foldRight.anchoredPosition=new Vector2(Mathf.Lerp(70,0,v),-131);foldRight.localEulerAngles=new Vector3(0,0,Mathf.Lerp(-18,0,v));foldRight.localScale=new Vector3(Mathf.Lerp(.72f,1,v),1,1);foldRight.GetComponent<RawImage>().color=new Color(1,1,1,Mathf.SmoothStep(0,1,v));}
            if(Stage=="wrap"&&bouquet!=null) {
                bouquet.localEulerAngles=new Vector3(0,0,Mathf.Sin(v*Mathf.PI)*-5); bouquet.localScale=Vector3.one*Mathf.Lerp(1.1f,1.02f,v); sound.Nearness(v);
                wan.root.anchoredPosition=new Vector2(-300+v*27,-110); xi.root.anchoredPosition=new Vector2(300-v*27,-110);
                wan.Pose(v); xi.Pose(v);
            }
        }
        void FinishWrap() {
            if(Busy||Stage!="wrap") return;
            Busy=true; CompletedWraps++; Events.Add("wrap:complete"); sound.Paper(true);
            LeanTween.value(gameObject,WrapProgress,1,.4f).setEaseOutCubic().setOnUpdate(ApplyWrap).setOnComplete(()=>{Busy=false; Advance();});
        }
        void ShowBow() {var bow=GameArt.Picture("finished ribbon",bouquet,"ui-kit",new Vector2(0,-110),new Vector2(110,78),GameArt.Cell(1,1));bow.gameObject.AddComponent<FlowerEndLabel>();}
        public void SetPaused(bool value) {
            if(Stage=="title"&&value) return;
            CancelDrag(); Paused=value; pausePanel.SetActive(value); Time.timeScale=value?0:1;
            if(value) {SetHover(null); Events.Add("pause");}
        }
        void ToggleSound() {sound.SetEnabled(!sound.Enabled); soundLabel.text=sound.Enabled?"Sound On":"Sound Off";}
        void Update() {
            if(!Paused) ambientTime+=Time.deltaTime;
            if(!Testing) {
                if(Input.GetKeyDown(KeyCode.Escape)) SetPaused(!Paused);
                if(Input.GetKeyDown(KeyCode.M)) ToggleSound();
                if(Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen=!Screen.fullScreen;
                if((Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return))&&!Paused&&!Busy) {if(Stage=="title") Begin(); else if(Stage=="pick") Confirm(); else if(Stage!="wrap"&&Stage!="end") Advance();}
                ScreenMove(Input.mousePosition);
                if(Input.GetMouseButtonDown(0)) ScreenDown(Input.mousePosition);
                if(Input.GetMouseButtonUp(0)) ScreenUp(Input.mousePosition);
            }
        }
        void OnApplicationFocus(bool focus) {if(!focus&&!Testing&&Stage!="title") SetPaused(true);}
        void OnDestroy() {Time.timeScale=1;}

        public RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size) {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f); rt.anchoredPosition=position; rt.sizeDelta=size; return rt;
        }
        public Image Block(string name,Transform parent,Vector2 p,Vector2 size,Color color) {
            var im=Rect(name,parent,p,size).gameObject.AddComponent<Image>(); im.color=color; im.raycastTarget=false; return im;
        }
        public Image Oval(string name,Transform parent,Vector2 p,Vector2 size,Color color) {var im=Block(name,parent,p,size,color); im.sprite=circle; return im;}
        public FlowerShape Polygon(string name,Transform parent,Vector2 p,Vector2 size,Color color,Vector2[] points) {
            var shape=Rect(name,parent,p,size).gameObject.AddComponent<FlowerShape>(); shape.color=color; shape.points=points; shape.raycastTarget=false; return shape;
        }
        public Text Label(string name,Transform parent,string text,Vector2 p,Vector2 size,int fontSize,Color color,TextAnchor align=TextAnchor.MiddleCenter,Font face=null) {
            var t=Rect(name,parent,p,size).gameObject.AddComponent<Text>(); t.font=face??font; t.text=text; t.fontSize=fontSize; t.color=color; t.alignment=align; t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; return t;
        }
        void Label(string name,Transform parent,Vector2 p,Vector2 size,string text,int fontSize) {Label(name,parent,text,p,size,fontSize,Ink);}
        RectTransform FlowerImage(string name,Transform parent,int flower,Vector2 p,float h) {
            var tx=textures[flower]; var rt=Rect(name,parent,p,new Vector2(h*tx.width/tx.height,h));
            var im=rt.gameObject.AddComponent<RawImage>(); im.texture=tx; im.raycastTarget=false; return rt;
        }
        FlowerHotspot Hotspot(string key,Transform parent,Vector2 p,Vector2 size,Action action,int flower=-1) {
            var image=Block(key,parent,p,size,new Color(1,1,1,0)); image.raycastTarget=true;
            var h=image.gameObject.AddComponent<FlowerHotspot>(); h.key=key; h.action=action; h.flower=flower; hotspots[key]=h; return h;
        }
        RectTransform MakeButton(string key,Transform parent,string text,Vector2 p,Vector2 size,Action action,int fontSize,bool filled) {
            var h=Hotspot(key,parent,p,size,action);
            h.GetComponent<Image>().color=filled?Color.white:new Color(1,1,1,0); if(filled)h.GetComponent<Image>().sprite=GameArt.Sprite(0,0);
            Label("button text",h.transform,text,Vector2.zero,size,fontSize,Ink); return (RectTransform)h.transform;
        }
        void TweenPulse(GameObject g) {if(!GameSettings.Data.reduceMotion)LeanTween.scale(g,Vector3.one*1.025f,.13f).setEaseOutCubic().setLoopPingPong(1);}
        Sprite Circle() {
            var tex=new Texture2D(96,96,TextureFormat.RGBA32,false); var pixels=new Color[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++) {float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(48,48)); pixels[y*96+x]=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(45.8f,47.3f,d)));}
            tex.SetPixels(pixels); tex.Apply(); return Sprite.Create(tex,new Rect(0,0,96,96),new Vector2(.5f,.5f),96);
        }
        public static Color Hex(string v) {ColorUtility.TryParseHtmlString("#"+v,out var c); return c;}
    }
    public sealed class FlowerEndLabel : MonoBehaviour {}
}
