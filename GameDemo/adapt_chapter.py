from pathlib import Path
p=Path(__file__).parent/'Wanxi/Assets/Flower/Runtime/FlowerShop.cs'
s=p.read_text(encoding='utf-8-sig')
s=s.replace('using Wanxi.Demo;','using Wanxi.Demo;\nusing Wanxi.Game;\nusing UnityEngine.SceneManagement;')
s=s.replace('static readonly Color Paper=Hex("F7F5F0"), Ink=Hex("464A43"), Muted=Hex("929589");','static readonly Color Paper=Hex("FBE9E3"), Ink=Hex("36577C"), Muted=Hex("8B7587");')
s=s.replace('static readonly Color Accent=Hex("7F927A"), Light=Hex("EAECE4"), Coral=Hex("C88C7D");','static readonly Color Accent=Hex("B18099"), Light=Hex("FBE9E3"), Coral=Hex("D897A9");')
s=s.replace('float ambientTime;','float ambientTime;\n        TemplateStoryView storyView;\n        public bool TextReady => storyView == null || storyView.Done;')
s=s.replace('Testing=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="-flower-test");','Testing=GameSettings.Testing; GameSettings.Load();')
s=s.replace('sound=gameObject.AddComponent<WanxiSound>(); sound.Initialize(!Testing); sound.Mood("roof","stay");','sound=gameObject.AddComponent<WanxiSound>(); sound.Initialize(!Testing); sound.MusicVolume=GameSettings.Data.music; sound.EffectsVolume=GameSettings.Data.effects; sound.Mood("roof","stay");\n            storyView=gameObject.AddComponent<TemplateStoryView>();')
s=s.replace('BuildStage(); ShowTitle();\n            if(Testing) gameObject.AddComponent<FlowerRuntimeQA>();','BuildStage(); Begin();')
a=s.index('        void BuildStage() {');b=s.index('        public void Begin() {',a)
s=s[:a]+'''        void BuildStage() {
            Camera.main.backgroundColor=Paper;
            var c=new GameObject("Flower chapter canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=c.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
            var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            root=Rect("Book",c.transform,Vector2.zero,new Vector2(1600,900));
            GameArt.Picture("Painted flower shop",root,"shop",Vector2.zero,new Vector2(1600,900));
            GameArt.Picture("Chapter header paper",root,"ui-kit",new Vector2(-480,382),new Vector2(560,100),GameArt.Cell(1,0));
            chapter=Label("chapter",root,"02  /  互相试探",new Vector2(-480,379),new Vector2(470,45),28,Ink,TextAnchor.MiddleLeft,serif);
            MakeButton("sound",root,"声音 开",new Vector2(555,391),new Vector2(125,45),ToggleSound,17,true);
            soundLabel=hotspots["sound"].GetComponentInChildren<Text>();
            MakeButton("pause",root,"暂停",new Vector2(695,391),new Vector2(95,45),()=>SetPaused(!Paused),17,true);
            world=Rect("Flower shop stage",root,Vector2.zero,new Vector2(1440,630));
            shelf=Rect("Shelf",world,new Vector2(-280,0),new Vector2(920,610));shelfFade=shelf.gameObject.AddComponent<CanvasGroup>();
            shelfFlower=new RectTransform[6];shelfPots=new RectTransform[6];for(int i=0;i<6;i++)BuildFlowerShelf(i);
            Rect("right divider",world,Vector2.zero,Vector2.one);Rect("bouquet halo",world,Vector2.zero,Vector2.one);
            var info=Rect("Flower meaning",world,new Vector2(490,242),new Vector2(430,150));flowerHintFade=info.gameObject.AddComponent<CanvasGroup>();
            GameArt.Picture("Flower meaning paper",info,"ui-kit",Vector2.zero,new Vector2(470,170),GameArt.Cell(1,0));
            flowerName=Label("flower name",info,"慢慢挑一束花",new Vector2(0,35),new Vector2(420,45),28,Ink,TextAnchor.MiddleCenter,serif);
            meaning=Label("flower meaning",info,"鼠标停在花上，看看花语",new Vector2(0,-7),new Vector2(400,35),18,Accent);
            flowerNote=Label("flower note",info,"",new Vector2(0,-42),new Vector2(410,30),16,Muted);
            bouquet=Rect("Your bouquet",world,new Vector2(490,12),new Vector2(360,350));
            paperLayer=Rect("Wrapping behind",bouquet,Vector2.zero,new Vector2(360,350));
            GameArt.Picture("Painted back wrapping",paperLayer,"wrapper",new Vector2(0,-40),new Vector2(260,260),new Rect(0,0,.5f,1));
            stemLayer=Rect("Stems",bouquet,Vector2.zero,new Vector2(350,350));
            foldLeft=GameArt.Picture("left wrapping fold",bouquet,"wrapper",new Vector2(-42,-83),new Vector2(110,220),new Rect(.5f,0,.25f,1)).rectTransform;
            foldRight=GameArt.Picture("right wrapping fold",bouquet,"wrapper",new Vector2(42,-83),new Vector2(110,220),new Rect(.75f,0,.25f,1)).rectTransform;
            GameArt.Picture("Count paper",world,"ui-kit",new Vector2(490,-180),new Vector2(440,50),GameArt.Cell(1,0));
            count=Label("selected count",world,"还没有选花",new Vector2(490,-180),new Vector2(420,35),16,Ink);
            selectionPanel=Rect("Selection actions",world,Vector2.zero,new Vector2(1600,700)).gameObject;
            MakeButton("confirm",selectionPanel.transform,"就选这些  →",new Vector2(490,-285),new Vector2(350,62),Confirm,23,true);
            MakeButton("clear",selectionPanel.transform,"重新挑选",new Vector2(490,-322),new Vector2(230,28),ClearSelection,15,false);
            actors=Rect("Illustrated actors",world,Vector2.zero,new Vector2(800,500));wan=new FlowerPuppet(this,actors,false,new Vector2(-160,-100));xi=new FlowerPuppet(this,actors,true,new Vector2(160,-100));actors.gameObject.SetActive(false);
            wrapPanel=Rect("Ribbon gesture",world,Vector2.zero,new Vector2(800,400)).gameObject;
            GameArt.Picture("Wrapping header",wrapPanel.transform,"ui-kit",new Vector2(0,245),new Vector2(710,94),GameArt.Cell(1,0));
            Label("ribbon label",wrapPanel.transform,"把这束花，系在一起",new Vector2(0,245),new Vector2(650,50),29,Ink,TextAnchor.MiddleCenter,serif);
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
            nextButton=MakeButton("next",footer,"继续  →",new Vector2(640,15),new Vector2(150,47),Advance,19,true).gameObject;
            endActions=Rect("End actions",root,new Vector2(0,-391),new Vector2(1000,80)).gameObject;
            MakeButton("again",endActions.transform,"再挑一束",new Vector2(-155,-8),new Vector2(250,55),Begin,21,true);
            MakeButton("endhome",endActions.transform,"回到主页",new Vector2(155,-8),new Vector2(250,55),ShowTitle,21,true);endActions.SetActive(false);
            titlePanel=Rect("Unused chapter cover",root,Vector2.zero,Vector2.one).gameObject;titleFade=titlePanel.AddComponent<CanvasGroup>();titlePanel.SetActive(false);
            BuildPause();if(FindObjectOfType<EventSystem>()==null)new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
        }
        void BuildFlowerShelf(int i) {
            float x=(i%3-1)*280,y=i<3?175:-120;
            var window=Rect("Flower clipping window",shelf,new Vector2(x,y+10),new Vector2(230,250));var mask=window.gameObject.AddComponent<RectMask2D>();mask.padding=new Vector4(0,70,0,0);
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
            Label("pause title",pausePanel.transform,"花还在这里，慢慢来。",new Vector2(0,220),new Vector2(1000,70),38,Ink,TextAnchor.MiddleCenter,serif);
            MakeButton("resume",pausePanel.transform,"继续挑花",new Vector2(0,85),new Vector2(370,65),()=>SetPaused(false),26,true);
            MakeButton("restart",pausePanel.transform,"重新开始这一章",new Vector2(0,-10),new Vector2(370,65),Begin,23,true);
            MakeButton("home",pausePanel.transform,"回到主页",new Vector2(0,-105),new Vector2(370,65),ShowTitle,23,true);
            MakeButton("quit",pausePanel.transform,"退出试玩",new Vector2(0,-200),new Vector2(370,65),()=>Application.Quit(),22,true);
            pausePanel.SetActive(false);
        }

'''+s[b:]
a=s.index('        public void ShowTitle() {');b=s.index('        void ResetStage() {',a)
s=s[:a]+'''        public void ShowTitle() {Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
'''+s[b:]
s=s.replace('if(Paused||Busy||story==null||!story.canContinue) return;','if(Paused||Busy||story==null||!story.canContinue) return;\n            if(!storyView.Done){storyView.FinishTypewriter();return;}')
s=s.replace('Stage=stage; Events.Add("stage:"+stage); caption.text=line;','Stage=stage; Events.Add("stage:"+stage); storyView.Show(caption,line);')
s=s.replace('wan.head.localEulerAngles=new Vector3(0,0,-5-v*5);','wan.head.localEulerAngles=new Vector3(0,0,-v*1.2f);')
s=s.replace('var h=image.gameObject.AddComponent<FlowerHotspot>();','var h=image.gameObject.AddComponent<FlowerHotspot>();')
s=s.replace('h.GetComponent<Image>().color=filled?Accent:new Color(1,1,1,0);','h.GetComponent<Image>().color=filled?Color.white:new Color(1,1,1,0); if(filled)h.GetComponent<Image>().sprite=GameArt.Sprite(0,0);')
s=s.replace('fontSize,filled?Color.white:Ink','fontSize,Ink')
s=s.replace('new Vector2(Mathf.Lerp(-86,-42,v),-90)','new Vector2(Mathf.Lerp(-78,-42,v),-83)').replace('new Vector2(Mathf.Lerp(86,42,v),-90)','new Vector2(Mathf.Lerp(78,42,v),-83)')
s=s.replace('ribbon.sizeDelta=new Vector2(Mathf.Max(1,470*WrapProgress),7)','ribbon.sizeDelta=new Vector2(Mathf.Max(1,470*WrapProgress),20)')
a=s.index('        void ShowBow() {');b=s.index('        public void SetPaused(',a)
s=s[:a]+'''        void ShowBow() {var bow=GameArt.Picture("finished ribbon",bouquet,"ui-kit",new Vector2(0,-110),new Vector2(110,78),GameArt.Cell(1,1));bow.gameObject.AddComponent<FlowerEndLabel>();}
'''+s[b:]
# Preserve the interaction implementation while adding a visible return arc for rejected drags.
s=s.replace('CancelDrag();\n                if(click||inside) AddFlower(f,from);\n                else {Events.Add("drop:return"); sound.Paper();}', '''if(click||inside){CancelDrag();AddFlower(f,from);}
                else {
                    var returning=floating;floating=null;dragging=false;dragFlower=-1;pressed=null;
                    var end=ToLocal(FlowerScreen(f));var start=returning.anchoredPosition;
                    LeanTween.value(returning.gameObject,0,1,.42f).setEaseOutCubic().setOnUpdate(v=>{returning.anchoredPosition=Vector2.Lerp(start,end,v)+new Vector2(0,Mathf.Sin(v*Mathf.PI)*55);returning.localScale=Vector3.one*Mathf.Lerp(1,.8f,v);}).setOnComplete(()=>Destroy(returning.gameObject));
                    Events.Add("drop:return");sound.Paper();
                }''')
# Footer remains visible at the end; UI texture behind the buttons is intentional.
s=s.replace('GameArt.Picture("Count paper",world','GameArt.Picture("Count paper",world')
p.write_text(s,encoding='utf-8')
print('Adapted flower chapter to bitmap art, reusable template dialogue and main-menu return.')
