using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public sealed class BouquetView:MonoBehaviour {
        public RectTransform Root {get;private set;}
        public readonly List<RectTransform> Stems=new List<RectTransform>();
        public int PaperIndex {get;private set;}
        RectTransform flowerLayer,decorLayer,botanicalClip;RawImage back,front,bow;float wrapping;bool hasBow;
        public float FrontPaperHeight=>front.rectTransform.sizeDelta.y;
        public float VisibleStemFloor {get;private set;}=-250;
        public int PaintedFlowerCount {get;private set;}
        public void Build(Transform parent,Vector2 p,float scale,bool wrap){
            Root=GameArt.Rect("Actual selected bouquet",parent,p,new Vector2(380,420));transform.SetParent(Root,false);
            back=StoryArt.Image("wrapping-papers",Root,new Vector2(0,-50),new Vector2(400,330),"Chosen tissue back",TeamArt.PaperUV(0,false));
            botanicalClip=GameArt.Rect("Stem occlusion behind paper",Root,new Vector2(0,75),new Vector2(600,650));botanicalClip.gameObject.AddComponent<RectMask2D>();
            decorLayer=GameArt.Rect("Foliage behind the flowers",botanicalClip,new Vector2(0,-75),Vector2.one);flowerLayer=GameArt.Rect("Flower stems",botanicalClip,new Vector2(0,-75),new Vector2(400,450));
            front=StoryArt.Image("wrapping-papers",Root,new Vector2(0,-90),new Vector2(300,350),"Long opaque tissue front",TeamArt.PaperUV(0,true));
            bow=StoryArt.Image("bow",Root,new Vector2(0,-148),new Vector2(110,68),"Cotton tie");Root.localScale=Vector3.one*scale;SetWrapping(wrap?1:0);
        }
        public void Render(BouquetState state){
            foreach(var s in Stems)Destroy(s.gameObject);Stems.Clear();for(int i=0;i<decorLayer.childCount;i++)Destroy(decorLayer.GetChild(i).gameObject);
            PaperIndex=state.paperIndex;back.uvRect=TeamArt.PaperUV(PaperIndex,false);front.uvRect=TeamArt.PaperUV(PaperIndex,true);
            var be=TeamArt.Get("paper-back-"+PaperIndex);var fe=TeamArt.Get("paper-front-"+PaperIndex);
            if(be!=null)back.rectTransform.sizeDelta=new Vector2(330f*be.w/be.h,330);
            if(fe!=null)front.rectTransform.sizeDelta=new Vector2(350f*fe.w/fe.h,350);
            if(state.stems==null)return;
            PaintedFlowerCount=0;
            for(int group=0;group<state.stems.Length;group++){
                var placement=state.stems[group];var stem=GameArt.Rect("flower-"+placement.id,flowerLayer,placement.position,new Vector2(160,360));stem.localEulerAngles=new Vector3(0,0,placement.angle);Stems.Add(stem);
                bool spray=placement.id=="campanula"||placement.id=="freesia"||placement.id=="alstroemeria"||placement.id=="lisianthus";
                int count=group==0?(spray?2:3):(spray?1:2);
                for(int n=0;n<count;n++){
                    float side=count==1?0:count==2?(n==0?-1:1):n-1;
                    float height=group==0?(n==1?355:330):(n==0?334:310);
                    var ink=StoryArt.Stem(placement.id,stem,Vector2.zero,height).rectTransform;ink.pivot=new Vector2(.5f,0);ink.anchoredPosition=new Vector2(side*(spray?24:33),-155+(n==1?12:0));ink.localEulerAngles=new Vector3(0,0,-side*5);PaintedFlowerCount++;
                }
            }
            for(int bit=0;bit<3;bit++){
                if((state.decorations&(1<<bit))==0)continue;string id=bit==0?"foliage":bit==1?"filler":"statice";
                for(int i=0;i<2;i++){float h=bit==0?280:305;var t=StoryArt.Texture(id);var leaf=StoryArt.Image(id,decorLayer,new Vector2((i==0?-1:1)*(bit==0?65:87),bit==0?-30:12),new Vector2(h*TeamArt.Aspect(id,t),h)).rectTransform;leaf.localEulerAngles=new Vector3(0,0,(i==0?1:-1)*(13+bit*7));leaf.SetAsFirstSibling();}
            }
            hasBow=(state.decorations&8)!=0;bow.gameObject.SetActive(hasBow);SetWrapping(wrapping);
        }
        public void SetWrapping(float value){wrapping=Mathf.Clamp01(value);back.color=new Color(1,1,1,wrapping);front.color=new Color(1,1,1,wrapping);front.rectTransform.localEulerAngles=new Vector3(0,0,Mathf.Lerp(-24,0,wrapping));front.rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(75,0,wrapping),-90);bow.color=new Color(1,1,1,hasBow?wrapping:0);VisibleStemFloor=Mathf.Lerp(-250,55,wrapping);float center=(VisibleStemFloor+400)/2;botanicalClip.anchoredPosition=new Vector2(0,center);botanicalClip.sizeDelta=new Vector2(650,400-VisibleStemFloor);flowerLayer.anchoredPosition=decorLayer.anchoredPosition=new Vector2(0,-center+55*wrapping);}
        public void PreviewPaper(){SetWrapping(0);back.color=Color.white;front.color=Color.clear;bow.color=new Color(1,1,1,hasBow?1:0);}
    }
}
