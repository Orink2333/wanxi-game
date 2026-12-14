using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityScreenNavigator.Runtime.Core.Page;
using UnityScreenNavigator.Runtime.Core.Shared;
using Wanxi.Demo;

namespace Wanxi.Game {
    internal sealed class SettingsPanel {
        public string SettingsCategory {get;private set;}="audio";
        Func<bool> canTurn;
        Dictionary<string,Slider> Sliders;
        NotebookCategoryTurn categoryTurn;
        NotebookMovie settingsMovie;
        readonly Dictionary<string,GameObject> settingsGroups=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Text> settingTabs=new Dictionary<string,Text>();
        public NotebookMovie Build(Transform page, Dictionary<string,Button> buttons, Dictionary<string,Slider> sliders,
            Action Back, Action ApplyAudio, Func<bool> ready, Action leave = null) {
            canTurn = ready;
            Sliders = sliders;
            Button B(string key,Transform parent,string label,Vector2 p,Vector2 size,Action action,bool art,int fs) {
                return buttons[key] = GameArt.Button(key,parent,label,p,size,action,art,fs);
            }
            var backdrop=page;
            var content=GameArt.Rect("Notebook controls",page,Vector2.zero,new Vector2(1600,900));var ink=content.gameObject.AddComponent<CanvasGroup>();page=content;
            GameArt.Text("settings heading",page,"SETTINGS",new Vector2(0,300),new Vector2(800,65),40,null,TextAnchor.MiddleCenter,true);
            var back=B("settings-back",page,"Back",new Vector2(-478,300),new Vector2(180,50),()=>{GameSettings.Save();Back();},false,21);SuppliedIcons.Draw(DeskIcon.Left,back.transform,new Vector2(-61,0),30);
            buttons["settings-close"]=SuppliedIcons.Button("settings-close",DeskIcon.Close,page,new Vector2(525,300),36,()=>{GameSettings.Save();Back();});
            settingsGroups.Clear();settingTabs.Clear();
            string[] ids={"display","audio","reading"},labels={"Display","Audio","Reading"};
            for(int i=0;i<ids.Length;i++){string id=ids[i];var group=GameArt.Rect(id+" settings",page,Vector2.zero,new Vector2(1100,600));settingsGroups[id]=group.gameObject;var tab=B("tab-"+id,page,labels[i],new Vector2(-198+i*218,408),new Vector2(175,44),()=>TurnSettingsCategory(id),false,23);settingTabs[id]=tab.GetComponentInChildren<Text>();}
            var audio=settingsGroups["audio"].transform;var display=settingsGroups["display"].transform;var reading=settingsGroups["reading"].transform;
            AddSlider(audio,"music","Music",100,GameSettings.Data.music,v=>{GameSettings.Data.music=v;ApplyAudio();});
            AddSlider(audio,"effects","Sound effects",0,GameSettings.Data.effects,v=>{GameSettings.Data.effects=v;ApplyAudio();});
            SuppliedIcons.Draw(DeskIcon.Music,audio,new Vector2(-507,100),30);
            GameArt.Text("audio hint",audio,leave == null ? "Set the mood for the flower shop." : "Chapter paused",new Vector2(0,-160),new Vector2(850,50),20,GameArt.Plum);
            AddSlider(reading,"textSpeed","Page speed",100,GameSettings.Data.textSpeed,v=>GameSettings.Data.textSpeed=v);
            GameArt.Text("reading hint",reading,"Scroll down to continue or up to go back.\nFinish each activity before moving on.\nDrag stems to arrange them. Press R to rotate.",new Vector2(0,-60),new Vector2(900,150),22,GameArt.Plum);
            Text fullscreen=null,reduce=null;
            GameArt.Text("fullscreen label",display,"Display mode",new Vector2(-355,100),new Vector2(230,45),24,null,TextAnchor.MiddleLeft);
            var fb=B("fullscreen",display,"",new Vector2(155,100),new Vector2(360,65),()=>{
                GameSettings.Data.fullscreen=!GameSettings.Data.fullscreen;GameShell.ApplyDisplayMode();fullscreen.text=GameSettings.Data.fullscreen?"Full screen":"Windowed";GameSettings.Save();
            },true,23);fullscreen=fb.GetComponentInChildren<Text>();fullscreen.text=GameSettings.Data.fullscreen?"Full screen":"Windowed";
            GameArt.Text("reduce label",display,"Reduce motion",new Vector2(-355,0),new Vector2(260,45),24,null,TextAnchor.MiddleLeft);
            var rb=B("reduce-motion",display,"",new Vector2(155,0),new Vector2(360,65),()=>{GameSettings.Data.reduceMotion=!GameSettings.Data.reduceMotion;GameSfx.Play("toggle_switch", .32f);reduce.text=GameSettings.Data.reduceMotion?"On":"Off";GameSettings.Save();},true,23);
            reduce=rb.GetComponentInChildren<Text>();reduce.text=GameSettings.Data.reduceMotion?"On":"Off";
            GameArt.Text("settings save notice",page,"Settings save automatically",new Vector2(0,-330),new Vector2(900,35),17,GameArt.Plum);
            ShowSettingsCategory("audio");
            if (leave != null) {
                B("ingame-resume",page,"Resume  Esc",new Vector2(-105,-250),new Vector2(192,52),Back,true,19);
                B("ingame-home",page,"Chapters",new Vector2(105,-250),new Vector2(192,52),leave,true,19);
            }
            foreach(var text in content.GetComponentsInChildren<Text>(true))text.font=GameArt.ChineseHand;
            settingsMovie=backdrop.gameObject.AddComponent<NotebookMovie>();settingsMovie.Build(ink,leave != null);
            categoryTurn=backdrop.gameObject.AddComponent<NotebookCategoryTurn>();categoryTurn.Build(settingsMovie);
            return settingsMovie;
        }
        void TurnSettingsCategory(string category){if(!canTurn()||category==SettingsCategory)return;var order=new[]{"display","audio","reading"};bool reverse=Array.IndexOf(order,category)<Array.IndexOf(order,SettingsCategory);var from=SettingsCategory;categoryTurn.Turn(()=>ShowSettingsCategory(category),reverse,()=>ShowSettingsCategory(from));}
        void ShowSettingsCategory(string category){SettingsCategory=category;foreach(var pair in settingsGroups)pair.Value.SetActive(pair.Key==category);foreach(var pair in settingTabs){pair.Value.fontStyle=pair.Key==category?FontStyle.Bold:FontStyle.Normal;pair.Value.color=pair.Key==category?GameArt.Blue:GameArt.Plum;} }
        void AddSlider(Transform page,string key,string name,float y,float value,Action<float> setter) {
            GameArt.Text(key+" label",page,name,new Vector2(-355,y),new Vector2(230,45),24,null,TextAnchor.MiddleLeft);
            var rt=GameArt.Rect(key+" slider",page,new Vector2(130,y),new Vector2(470,58));
            var track=GameArt.Rect("track",rt,Vector2.zero,new Vector2(470,5)).gameObject.AddComponent<Image>();track.sprite=StoryArt.Sprite("slider-quiet");track.raycastTarget=true;
            var hit=GameArt.Rect("slider hit area",rt,Vector2.zero,new Vector2(470,58)).gameObject.AddComponent<Image>();hit.color=Color.clear;
            var handleArea=GameArt.Rect("flower thumb position",rt,Vector2.zero,new Vector2(55,0));
            var handle=GameArt.Rect("quiet thumb",handleArea,Vector2.zero,new Vector2(23,23)).gameObject.AddComponent<Image>();handle.sprite=StoryArt.Sprite("knob-quiet");handle.preserveAspect=true;
            var slider=rt.gameObject.AddComponent<Slider>();slider.direction=Slider.Direction.LeftToRight;slider.handleRect=handleArea;slider.targetGraphic=handle;slider.transition=Selectable.Transition.None;slider.minValue=0;slider.maxValue=1;slider.value=value;
            var percent=GameArt.Text(key+" percent",page,Mathf.RoundToInt(value*100)+"%",new Vector2(445,y),new Vector2(120,45),22);
            slider.onValueChanged.AddListener(v=>{setter(v);GameSfx.Play("settings_adjust", .23f, .12f);percent.text=Mathf.RoundToInt(v*100)+"%";GameSettings.Save();});Sliders[key]=slider;
        }
    }
}
