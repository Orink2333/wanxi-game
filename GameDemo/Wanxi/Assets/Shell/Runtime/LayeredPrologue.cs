using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    // Each drawing stays on its own layer. Wheel distance drives the local shot before the pager releases.
    public sealed class LayeredPrologue:MonoBehaviour {
        public const int Count=7;
        public int ActivePanel {get;private set;}
        public float Progress=>progress[ActivePanel];
        public float TargetProgress=>target[ActivePanel];
        public bool IsSettled=>Mathf.Abs(Progress-TargetProgress)<.001f;
        public bool AtStart=>IsSettled&&TargetProgress<.001f;
        public bool Complete=>IsSettled&&TargetProgress>.999f;
        public bool Released=>Complete&&Time.unscaledTime-completedAt[ActivePanel]>.10f;
        public bool FacingFront=>LinFacingFront&&XiaFacingFront;
        public bool LinFacingFront {get;private set;}
        public bool XiaFacingFront {get;private set;}
        public float LinFlipWidth=>linCard.localScale.x;
        public float XiaFlipWidth=>xiaCard.localScale.x;
        public float HugAmount {get;private set;}
        public float StreetX=>street.rectTransform.anchoredPosition.x;
        public float WalkX=>walk.rectTransform.anchoredPosition.x;
        public float ShopX=>walkingShop.rectTransform.anchoredPosition.x;
        public float VaseY=>vase.rectTransform.anchoredPosition.y;
        public float XiaBubbleAlpha=>xiaBubble.color.a;
        public float LinBubbleAlpha=>linBubble.color.a;
        public float ClerkRise {get;private set;}
        public ChapterPopSound Sound {get;private set;}
        readonly float[] progress=new float[Count],target=new float[Count],completedAt=new float[Count],velocity=new float[Count];
        StoryboardChapter chapter;
        RawImage vase,xiaBubble,linBubble,street,walk,walkingShop,arrivalShop,arrivalClerk,arrivalLeft,arrivalRight,counter;
        RawImage neutral,questionClerk,linBack,linFront,xiaBack,xiaFront,questionHug,questionBubble,questionHeart,detailFrame,detail,detailHeart,lastHug,lastHat,lastSurprise,lastHeart;
        RectTransform linCard,xiaCard,counterClip;Text questionLine,jokeLine;
        public void Build(StoryboardChapter owner,RectTransform[] frames){
            chapter=owner;Sound=gameObject.AddComponent<ChapterPopSound>();Sound.Initialize();for(int i=0;i<Count;i++)completedAt[i]=-100;
            for(int i=0;i<Count;i++)frames[i].gameObject.AddComponent<RectMask2D>();
            vase=LayeredArt.Image("vase",frames[0],new Vector2(0,-10),680);
            xiaBubble=LayeredArt.Image("xia-bubble",frames[0],new Vector2(420,155),220);
            linBubble=LayeredArt.Image("lin-bubble",frames[0],new Vector2(-430,190),225);
            street=LayeredArt.Image("street",frames[1],new Vector2(290,30),760);
            var edge=new Material(Shader.Find("Wanxi/PaperArtwork"));edge.SetFloat("_Feather",.045f);street.material=edge;
            walkingShop=LayeredArt.Image("shop",frames[1],new Vector2(1240,-20),640);
            walk=LayeredArt.Image("walk",frames[1],new Vector2(-1100,-80),450);
            arrivalShop=LayeredArt.Image("shop",frames[2],new Vector2(0,-20),730);
            arrivalClerk=LayeredArt.Image("clerk",frames[2],new Vector2(0,-65),400);
            counterClip=GameArt.Rect("Original storefront counter occlusion",frames[2],new Vector2(0,-285),new Vector2(750,290));counterClip.gameObject.AddComponent<RectMask2D>();
            counter=LayeredArt.Image("shop",counterClip,new Vector2(0,265),730);
            arrivalLeft=LayeredArt.Image("back-left",frames[2],new Vector2(-340,-180),420);
            arrivalRight=LayeredArt.Image("back-right",frames[2],new Vector2(340,-180),420);
            neutral=LayeredArt.Image("front",frames[3],new Vector2(0,-30),520);
            questionClerk=LayeredArt.Image("clerk",frames[4],new Vector2(0,155),300);
            linCard=GameArt.Rect("Lin independent turning card",frames[4],new Vector2(-205,-80),new Vector2(330,440));
            xiaCard=GameArt.Rect("Xia independent turning card",frames[4],new Vector2(205,-80),new Vector2(355,440));
            linBack=LayeredArt.Image("back-left",linCard,Vector2.zero,440);
            linFront=LayeredArt.Image("front-lin",linCard,Vector2.zero,440);
            xiaBack=LayeredArt.Image("back-right",xiaCard,Vector2.zero,440);
            xiaFront=LayeredArt.Image("front-xia",xiaCard,Vector2.zero,440);
            questionHug=LayeredArt.Image("hug",frames[4],new Vector2(0,-65),470);
            questionBubble=LayeredArt.Image("question",frames[4],new Vector2(-275,285),112);
            questionHeart=LayeredArt.Image("heart",frames[4],new Vector2(335,170),110);
            questionLine=Line(frames[4],"Florist: Are you two a couple?");jokeLine=Line(frames[4],"Duska: We're a couple.");
            detailFrame=LayeredArt.Image("detail-frame",frames[5],new Vector2(0,30),540);
            var closeup=GameArt.Rect("Embrace close-up crop",frames[5],new Vector2(0,30),new Vector2(1120,500));closeup.gameObject.AddComponent<RectMask2D>();
            detail=LayeredArt.Image("detail",closeup,Vector2.zero,500);detailHeart=LayeredArt.Image("heart",frames[5],new Vector2(480,280),95);
            lastHug=LayeredArt.Image("hug",frames[6],new Vector2(0,45),580);
            lastHat=LayeredArt.Image("clerk-hat",frames[6],new Vector2(0,-360),105);
            lastSurprise=LayeredArt.Image("surprise",frames[6],new Vector2(295,-260),125);lastHeart=LayeredArt.Image("heart",frames[6],new Vector2(-355,245),115);
            var margin=new Material(Shader.Find("Wanxi/ChapterMargin"));
            for(int i=0;i<Count;i++){var paper=GameArt.Rect("Warm paper edge",frames[i],Vector2.zero,new Vector2(1440,810)).gameObject.AddComponent<Image>();paper.color=GameArt.Hex("F9F1E5");paper.material=margin;paper.raycastTarget=false;Apply(i,0,0,false);}
        }
        static Text Line(Transform parent,string text){var line=GameArt.Text("Approved story dialogue",parent,text,new Vector2(0,-355),new Vector2(1150,54),27,GameArt.Blue);line.font=GameArt.ChineseHand;return line;}
        public void Enter(int panel){if(panel<0||panel>=Count)return;ActivePanel=panel;Apply(panel,progress[panel],progress[panel],false);}
        public void Scroll(float wheel){float speed=ActivePanel==1?.075f:.22f;float p=Mathf.Clamp01(target[ActivePanel]-wheel*speed);// The turn and embrace are actions, not poses at which the reader can park.
            if(ActivePanel==4){
                if (wheel < 0 && target[ActivePanel] < .39f && p >= .39f) p = .39f;
                else if (wheel < 0 && target[ActivePanel] >= .39f && target[ActivePanel] < .75f) p = .75f;
                else if (wheel > 0 && target[ActivePanel] > .39f && p < .75f) p = .39f;
                if(p>.79f && p<1)p=wheel<0?1:.79f;
            }
            target[ActivePanel]=p>.9999f?1:p<.0001f?0:p;}
        void Update(){
            if(chapter==null||chapter.PanelIndex>=Count||!chapter.Ready)return;
            int i=ActivePanel;float before=progress[i],p=GameSettings.Data.reduceMotion?target[i]:Mathf.SmoothDamp(before,target[i],ref velocity[i],Mathf.Lerp(.16f,.085f,GameSettings.Data.textSpeed),4.8f,Mathf.Min(.05f,Time.unscaledDeltaTime));
            if(Mathf.Abs(p-target[i])<.001f){p=target[i];velocity[i]=0;}progress[i]=p;
            if(p==1&&before<1)completedAt[i]=Time.unscaledTime;
            Apply(i,p,before,true);
        }
        static float Part(float p,float a,float b)=>Mathf.InverseLerp(a,b,p);
        static float Soft(float p)=>p*p*(3-2*p);
        static float Spring(float p){if(GameSettings.Data.reduceMotion)return p;if(p<=0||p>=1)return p;float q=p-1;return 1+2.35f*q*q*q+1.35f*q*q;}
        static void Opacity(RawImage im,float a){im.color=new Color(1,1,1,Mathf.Clamp01(a));}
        static void Pop(RawImage im,float t){Opacity(im,Mathf.Clamp01(t*5));float scale=Mathf.LerpUnclamped(.72f,1,Spring(t));float squash=GameSettings.Data.reduceMotion?0:Mathf.Sin(t*Mathf.PI*2)*.06f*(1-t);im.rectTransform.localScale=new Vector3(scale*(1+squash),scale*(1-squash*.7f),1);}
        static void TextOpacity(Text text,float a){var c=text.color;c.a=Mathf.Clamp01(a);text.color=c;}
        void Cue(float before,float p,float threshold,bool emit,float strength=1){if(emit&&p>=threshold&&before<threshold)Sound.Pop(strength);}
        static void TurnCard(RectTransform card,RawImage back,RawImage front,float turn,float hug,float direction){
            float eased=Soft(turn),width=Mathf.Max(.002f,Mathf.Abs(Mathf.Cos(eased*Mathf.PI)));
            card.localScale=new Vector3(width,1+Mathf.Sin(turn*Mathf.PI)*.025f,1);
            card.localEulerAngles=new Vector3(0,0,direction*Mathf.Sin(turn*Mathf.PI)*2.5f);
            card.anchoredPosition=new Vector2(direction*Mathf.Lerp(205,145,Soft(hug)),-80+Mathf.Sin(turn*Mathf.PI)*14);
            Opacity(back,turn<.5f?1:0);Opacity(front,turn>=.5f?1-hug:0);
        }
        void Apply(int index,float p,float before,bool emit){
            switch(index){
                case 0:{
                    float t=Part(p,0,.34f);vase.rectTransform.anchoredPosition=new Vector2(0,Mathf.Lerp(-750,-10,Soft(t)));Opacity(vase,Part(p,0,.15f));
                    Pop(linBubble,Part(p,.35f,.66f));Pop(xiaBubble,Part(p,.70f,1));Cue(before,p,.02f,emit,.6f);Cue(before,p,.37f,emit,.7f);Cue(before,p,.72f,emit,.7f);break;
                }
                case 1:{
                    float enter=Part(p,0,.27f),travel=Soft(Part(p,.27f,1));float bob=GameSettings.Data.reduceMotion?0:Mathf.Sin(travel*Mathf.PI*15)*9*Mathf.Sin(travel*Mathf.PI);
                    walk.rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(-1100,-300,Soft(enter)),-75+bob);Opacity(walk,Part(p,0,.08f));
                    walk.rectTransform.localEulerAngles=new Vector3(0,0,GameSettings.Data.reduceMotion?0:Mathf.Sin(travel*Mathf.PI*15)*1.1f);
                    street.rectTransform.anchoredPosition=new Vector2(290-travel*690,30);Opacity(street,Part(p,.22f,.38f));
                    walkingShop.rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(1240,400,Soft(Part(p,.58f,1))),-20);Opacity(walkingShop,Part(p,.56f,.67f));if (emit && Mathf.FloorToInt(p*16) != Mathf.FloorToInt(before*16))
                        GameSfx.Play("flower_street_steps", .39f, .16f);
                    break;
                }
                case 2:{
                    float store=Part(p,0,.30f),clerk=Part(p,.32f,.62f),people=Part(p,.65f,1);float y=Mathf.Lerp(-800,-20,Soft(store));
                    arrivalShop.rectTransform.anchoredPosition=new Vector2(0,y);Opacity(arrivalShop,store*5);counterClip.anchoredPosition=new Vector2(0,y-265);Opacity(counter,store*5);
                    arrivalClerk.rectTransform.anchoredPosition=new Vector2(0,Mathf.Lerp(-500,-65,Soft(clerk)));Opacity(arrivalClerk,clerk*5);
                    arrivalLeft.rectTransform.anchoredPosition=new Vector2(Mathf.LerpUnclamped(-1000,-340,Spring(people)),-180);arrivalRight.rectTransform.anchoredPosition=new Vector2(Mathf.LerpUnclamped(1000,340,Spring(people)),-180);Opacity(arrivalLeft,people*5);Opacity(arrivalRight,people*5);
                    Cue(before,p,.02f,emit,.6f);Cue(before,p,.34f,emit,.7f);Cue(before,p,.67f,emit);break;
                }
                case 3:Pop(neutral,Part(p,.06f,.83f));neutral.rectTransform.anchoredPosition=new Vector2(0,Mathf.Lerp(-180,-30,Soft(Part(p,0,.75f))));Cue(before,p,.08f,emit);break;
                case 4:{
                    ClerkRise=Part(p,0,.25f);questionClerk.rectTransform.anchoredPosition=new Vector2(0,Mathf.Lerp(-470,155,Soft(ClerkRise)));Opacity(questionClerk,ClerkRise*6);
                    float ask=Part(p,.26f,.39f),linTurn=Part(p,.43f,.66f),xiaTurn=Part(p,.49f,.72f),hug=Part(p,.79f,1);HugAmount=hug;
                    LinFacingFront=linTurn>=.5f;XiaFacingFront=xiaTurn>=.5f;
                    TurnCard(linCard,linBack,linFront,linTurn,hug,-1);TurnCard(xiaCard,xiaBack,xiaFront,xiaTurn,hug,1);
                    questionHug.rectTransform.localScale=new Vector3(-1,1,1)*Mathf.LerpUnclamped(.96f,1,Spring(hug));Opacity(questionHug,hug);
                    Pop(questionBubble,ask);Opacity(questionBubble,ask*(1-Part(p,.63f,.75f)));Pop(questionHeart,Part(p,.84f,1));
                    TextOpacity(questionLine,ask*(1-Part(p,.60f,.73f)));TextOpacity(jokeLine,Part(p,.75f,.90f));Cue(before,p,.28f,emit,.6f);Cue(before,p,.79f,emit);break;
                }
                case 5:{float t=Part(p,0,.55f);Opacity(detailFrame,t*4);Opacity(detail,t*4);detail.rectTransform.localScale=new Vector3(-1,1,1)*Mathf.Lerp(.94f,1,Soft(t));Pop(detailHeart,Part(p,.59f,1));Cue(before,p,.62f,emit,.7f);break;}
                case 6:{
                    Pop(lastHug,Part(p,0,.42f));lastHug.rectTransform.localScale=new Vector3(-lastHug.rectTransform.localScale.x,lastHug.rectTransform.localScale.y,1);lastHat.rectTransform.anchoredPosition=new Vector2(0,Mathf.Lerp(-530,-360,Soft(Part(p,.43f,.70f))));Opacity(lastHat,Part(p,.43f,.59f));Pop(lastSurprise,Part(p,.71f,1));Pop(lastHeart,Part(p,.25f,.58f));Cue(before,p,.02f,emit);Cue(before,p,.73f,emit,.7f);break;
                }
            }
        }
    }
}
