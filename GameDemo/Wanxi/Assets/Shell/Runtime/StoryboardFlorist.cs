using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed partial class StoryboardChapter {
    readonly List<RawImage> ingredientCards=new List<RawImage>(),tissueCards=new List<RawImage>();
    readonly List<Image> shelfChecks=new List<Image>(),ingredientChecks=new List<Image>(),tissueChecks=new List<Image>();
    Text packAction,packingStem;int shelfHover=-1;Material floristCardEdge;
    Material FloristCardEdge {get{if(floristCardEdge==null){floristCardEdge=new Material(Shader.Find("Wanxi/PaperArtwork"));floristCardEdge.SetFloat("_Feather",.045f);}return floristCardEdge;}}
    static readonly Color FloristInk=GameArt.Hex("675451"),FloristQuiet=GameArt.Hex("9A8375");
    Text FloristText(string name,Transform parent,string value,Vector2 p,Vector2 size,int fs,Color? color=null){var t=GameArt.Text(name,parent,value,p,size,fs,color??FloristInk);t.font=GameArt.ChineseHand;return t;}
    RawImage FloristPicture(string id,Transform parent,Vector2 p,float h,string name=null){var t=StoryArt.Texture(id);return StoryArt.Image(id,parent,p,new Vector2(h*TeamArt.Aspect(id,t),h),name);}
    Button FloristButton(string key,Transform parent,Vector2 p,Vector2 size,Action action,string paper,out RawImage painted){
        var root=GameArt.Rect(key+" painted tile",parent,p,size);painted=StoryArt.Image(paper,root,Vector2.zero,size);
        var hit=StoryArt.Hit(key,root,Vector2.zero,size);var b=hit.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>action());Buttons[key]=b;root.gameObject.AddComponent<PaperHover>();return b;
    }
    void BuildShelf(){
        photos[7].GetComponent<RawImage>().enabled=false;
        FloristText("Flower shelf heading",frames[7],"Choose a Flower",new Vector2(0,365),new Vector2(700,54),34);
        FloristText("Flower shelf guidance",frames[7],"Hover for meanings · Click to choose · Scroll to continue",new Vector2(0,330),new Vector2(850,36),20,FloristQuiet);
        StoryArt.Image("shelf-plank",frames[7],new Vector2(0,-31),new Vector2(1320,96),"Upper painted wooden shelf");
        StoryArt.Image("shelf-plank",frames[7],new Vector2(0,-351),new Vector2(1320,96),"Lower painted wooden shelf");
        for(int i=0;i<8;i++){
            int index=i;float x=-510+(i%4)*340;float rim=i<4?95:-225;
            var root=GameArt.Rect("Shelf choice / "+FlowerIds[i],frames[7],new Vector2(x,rim),new Vector2(256,310));
            var flowers=GameArt.Rect("Living flower cluster",root,new Vector2(0,104),new Vector2(240,240));
            bool spray=i==0||i==1||i==4||i==5;int count=spray?2:3;
            for(int n=0;n<count;n++){
                float side=count==2?(n==0?-1:1):n-1;float h=n==1?205:192;
                var stem=StoryArt.Stem(FlowerIds[i],flowers,new Vector2(side*(spray?29:39),n==1?5:-4),h).rectTransform;
                stem.localEulerAngles=new Vector3(0,0,-side*6);
            }
            FloristPicture("flower-bucket",root,new Vector2(0,-50),112,"Painted bucket hides cut ends");
            StoryArt.Image("label-card",root,new Vector2(0,-56),new Vector2(156,43),"Handwritten flower tag");
            FloristText("Flower name",root,FlowerNames[i],new Vector2(-4,-55),new Vector2(142,40),FlowerIds[i]=="campanula"?17:20);
            var check=SuppliedIcons.Draw(DeskIcon.Check,root,new Vector2(90,-54),24);check.gameObject.SetActive(false);shelfChecks.Add(check);
            var hit=StoryArt.Hit("flower-"+i,root,new Vector2(0,62),new Vector2(260,302));
            var b=hit.gameObject.AddComponent<Button>();b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>SelectFlower(index));Buttons["flower-"+i]=b;
            var pointer=hit.gameObject.AddComponent<StoryPointer>();pointer.hover=over=>{
                shelfHover=over?index:-1;RefreshShelfChoice();LeanTween.cancel(flowers.gameObject);
                LeanTween.value(flowers.gameObject,flowers.anchoredPosition.y,over?115:104,GameSettings.Duration(.24f)).setEaseOutCubic().setOnUpdate((float y)=>flowers.anchoredPosition=new Vector2(0,y));
            };
        }
        shelfMeaning=FloristText("Flower meaning on hover",frames[7],"Hover over a flower",new Vector2(0,-397),new Vector2(1040,46),22);
        RefreshShelfChoice();
    }
    void RefreshShelfChoice(){
        for(int i=0;i<shelfChecks.Count;i++)shelfChecks[i].gameObject.SetActive(State.mainIndex==i);
        if(shelfMeaning==null)return;int index=shelfHover>=0?shelfHover:State.mainIndex;
        shelfMeaning.text=index<0?"Hover over a flower":FlowerNames[index]+"  ·  "+FlowerMeanings[index]+(shelfHover<0?"   Selected · Scroll down":"");
    }
    void BuildArrangement(){
        photos[9].GetComponent<RawImage>().enabled=false;
        StoryArt.Image("packing-mat",frames[9],new Vector2(12,-12),new Vector2(728,550),"Quiet painted wrapping work surface");
        FloristText("Packing heading",frames[9],"Wrap Your Bouquet",new Vector2(0,365),new Vector2(700,54),34);
        packingSummary=FloristText("Bouquet instructions",frames[9],"Drag stems to arrange · Press R to rotate",new Vector2(0,318),new Vector2(1000,38),21,FloristQuiet);
        arrangement=NewBouquet(frames[9],new Vector2(0,9),1.03f,false);
        FloristText("Ingredients heading",frames[9],"Finishing Touches",new Vector2(-523,270),new Vector2(350,45),27);
        string[] ids={"foliage","filler","statice","bow"},names={"Eucalyptus","Baby's breath","Forget-me-not","Twine bow"};
        for(int i=0;i<4;i++){
            int choice=i;var p=new Vector2(i%2==0?-605:-445,i<2?155:-34);
            var button=FloristButton("decoration-"+i,frames[9],p,new Vector2(140,165),()=>Decorate(choice+1),"option-card",out var tile);ingredientCards.Add(tile);
            var tileRoot=button.transform.parent;
            FloristPicture(ids[i],tileRoot,new Vector2(0,17),i==3?65:100,"Painted ingredient sample");
            decorationLabels.Add(FloristText("Ingredient label",tileRoot,names[i],new Vector2(0,-57),new Vector2(135,35),16));
            var check=SuppliedIcons.Draw(DeskIcon.Check,tileRoot,new Vector2(47,56),22);ingredientChecks.Add(check);
        }
        var clear=FloristButton("clear-decorations",frames[9],new Vector2(-523,-197),new Vector2(270,60),ClearDecorations,"label-card",out var clearPaper);
        SuppliedIcons.Draw(DeskIcon.Delete,clear.transform.parent,new Vector2(-91,0),30);FloristText("Clear ingredients",clear.transform.parent,"Clear extras",new Vector2(18,0),new Vector2(170,42),21);
        FloristText("Paper heading",frames[9],"Choose a Wrap",new Vector2(535,270),new Vector2(320,45),27);
        string[] paperNames={"Ivory","Blush","Sage"};
        for(int i=0;i<3;i++){
            int choice=i;var button=FloristButton("paper-"+i,frames[9],new Vector2(535,164-i*98),new Vector2(252,82),()=>ChoosePaper(choice),"label-card",out var tile);tissueCards.Add(tile);
            var tileRoot=button.transform.parent;
            StoryArt.Image("wrapping-papers",tileRoot,new Vector2(-73,0),new Vector2(47,62),"Folded paper swatch",TeamArt.PaperUV(i,true));
            paperLabels.Add(FloristText("Paper label",tileRoot,paperNames[i],new Vector2(17,0),new Vector2(143,48),22));
            var check=SuppliedIcons.Draw(DeskIcon.Check,tileRoot,new Vector2(105,0),22);tissueChecks.Add(check);
        }
        var pack=FloristButton("confirm-arrangement",frames[9],new Vector2(535,-179),new Vector2(252,86),ConfirmArrangement,"label-card",out var packPaper);
        SuppliedIcons.Draw(DeskIcon.Check,pack.transform.parent,new Vector2(-76,0),40);packAction=FloristText("Pack action",pack.transform.parent,"Wrap",new Vector2(21,0),new Vector2(160,52),27);
        var rotate=FloristButton("rotate-stem",frames[9],new Vector2(-124,-330),new Vector2(218,60),()=>RotateSelected(15),"label-card",out var rotatePaper);
        SuppliedIcons.Draw(DeskIcon.Reset,rotate.transform.parent,new Vector2(-73,0),32);FloristText("Rotate stem",rotate.transform.parent,"Rotate",new Vector2(24,0),new Vector2(155,44),20);
        var reset=FloristButton("reset-arrangement",frames[9],new Vector2(124,-330),new Vector2(218,60),ResetArrangement,"label-card",out var resetPaper);
        SuppliedIcons.Draw(DeskIcon.Left,reset.transform.parent,new Vector2(-73,0),30);FloristText("Reset arrangement",reset.transform.parent,"Reset",new Vector2(24,0),new Vector2(155,44),20);
        packingStem=FloristText("Selected stem guidance",frames[9],"",new Vector2(0,-263),new Vector2(630,36),19,FloristQuiet);
        FloristText("Wrapping hint",frames[9],"Choose your flowers and paper, then wrap the bouquet.",new Vector2(0,-396),new Vector2(1050,40),20,FloristQuiet);
    }
    void RefreshPackingChoices(){
        for(int i=0;i<ingredientCards.Count;i++){bool active=(State.decorations&(1<<i))!=0;ingredientCards[i].color=active?Color.white:new Color(1,1,1,.72f);ingredientChecks[i].gameObject.SetActive(active);}
        for(int i=0;i<tissueCards.Count;i++){bool active=State.paperIndex==i;tissueCards[i].color=active?Color.white:new Color(1,1,1,.67f);tissueChecks[i].gameObject.SetActive(active);}
        if(packingSummary!=null)packingSummary.text=State.arranged?"All wrapped up · Scroll down to go home":"Drag stems to arrange · Press R to rotate";
        if(packAction!=null)packAction.text=State.arranged?"Wrapped":"Wrap";
        if(packingStem!=null&&State.stems!=null)packingStem.text=State.arranged?"Change the paper or extras to adjust the bouquet.":"Adjusting: "+FlowerNames[Array.IndexOf(FlowerIds,State.stems[SelectedStem].id)];
        foreach(var handle in stemHandles)if(handle!=null)handle.gameObject.SetActive(!State.arranged);
    }
 }
}
