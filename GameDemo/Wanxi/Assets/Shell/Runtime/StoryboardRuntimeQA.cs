using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wanxi.Game {
 public sealed partial class StoryboardRuntimeQA:MonoBehaviour {
    [Serializable]public sealed class Report {public bool passed;public string engine,version;public int width,height;public List<string> checks=new List<string>(),failures=new List<string>();}
    readonly Report report=new Report();string output;bool done;float began;
    void Awake(){began=Time.realtimeSinceStartup;output=Argument("-wanxi-output")??"D:/WanxiStoryboardQA";Directory.CreateDirectory(output);Application.logMessageReceived+=Log;}
    void OnDestroy(){Application.logMessageReceived-=Log;}
    void Log(string value,string stack,LogType kind){if(kind==LogType.Exception||kind==LogType.Error||kind==LogType.Assert){report.failures.Add(value+"\n"+stack);Finish();}}
    void Update(){if(!done&&Time.realtimeSinceStartup-began>240){report.failures.Add("QA timed out");Finish();}}
    IEnumerator Start(){
        report.engine=Application.unityVersion;report.version=Application.version;report.width=Screen.width;report.height=Screen.height;
        yield return Until(()=>OpeningSequence.Instance!=null);var intro=OpeningSequence.Instance;intro.ManualPreview=true;
        Check(!GameShell.Instance.Ready,"Opening blocks navigation until complete or skipped");
        var pencil=intro.WritingSound.Clip;Check(pencil!=null&&pencil.frequency==44100&&pencil.length>3.4f,"Recorded pencil audio is included and loaded in Unity");
        if(pencil!=null){var samples=new float[pencil.samples*pencil.channels];bool read=pencil.GetData(samples,0);Check(read&&samples.Any(x=>Mathf.Abs(x)>.05f),"Pencil recording contains audible sample data");}
        for(int i=0;i<=24;i++){
            intro.SetPreview(i*.2f);
            if(i==0)Check(intro.LogoProgress==0&&intro.ObjectProgress<0&&intro.WritingSound.Envelope==0,"Opening begins with only solid homepage colour");
            if(i==8){Check(intro.LogoProgress>0&&intro.LogoProgress<1&&intro.ObjectProgress<0,"Logo strokes advance while desk remains hidden");Check(intro.WritingSound.Envelope>.9f,"Writing audio envelope follows the active pen");}
            if(i==18){Check(intro.LogoProgress==1&&intro.ObjectProgress<0,"Whole logo is drawn before desk objects arrive");Check(intro.WritingSound.Envelope==0,"Writing sound ends with the last logo stroke");}
            yield return Shot("opening-"+i.ToString("D2"));
        }
        Click(new Vector2(Screen.width*.5f,Screen.height*.5f));yield return null;Check(intro.Finished&&intro.WritingSound.Envelope==0,"Skipping opening stops writing sound");
        yield return MenuReady();Check(GameShell.Instance.ActivePage=="home","Starts on supplied cover with shared screen navigator");
        var clock=FindObjectOfType<DeskClock>();Check(clock!=null&&clock.Displayed==DeskClock.Format(DateTime.Now),"Watch displays current local system time");
        var desk=FindObjectOfType<HomeDesk>();
        Check(desk!=null&&desk.Background.texture==Resources.Load<Texture2D>("HomeLayout/desk-layout"),"Homepage displays the exact newly supplied composition");
        Check(desk.Background.texture.width==1840&&desk.Background.texture.height==1035&&desk.Background.rectTransform.sizeDelta==new Vector2(1600,900),"New homepage preserves its source aspect ratio without stretching");
        Check(HomeLayout.Regions.Length==14&&HomeLayout.Regions.Select(r=>r.delay).Distinct().Count()>10,"Fourteen homepage objects retain independently staggered arrival timing");
        Check(desk.Painting.GetTexture("_Timing")==Resources.Load<Texture2D>("GameConfig/HomeLayoutTiming"),"New layout uses a separate object and handwriting timing texture");
        Check(Mathf.Abs(Mathf.DeltaAngle(clock.transform.eulerAngles.z,-20))<.1f,"Real-time watch digits follow the new tilted watch face");
        Check(desk.ClockGroup.alpha==1&&desk.ArrivalSound.TimelineCueCount==14,"Every object and the real-time watch finish their arrival");
        var tap=desk.ArrivalSound.Clip;var tapSamples=new float[tap.samples];Check(tap.GetData(tapSamples,0)&&tapSamples.Any(x=>Mathf.Abs(x)>.02f),"Quiet object entrance Foley contains audible original samples");
        Check(desk.ArrivalSound.PlayedCount==0,"Skipping the opening and manual preview do not burst late arrival sounds");
        desk.ArrivalSound.SetTimeline(-.02f,false);for(int i=0;i<=20;i++)desk.ArrivalSound.SetTimeline(i*.02f,true);
        Check(desk.ArrivalSound.PlayedCount==14&&desk.ArrivalSound.LastGain<=GameSettings.Data.effects*.121f,"Each object arrival receives one deliberately low-volume cue");
        var music=Wanxi.Demo.WanxiMusic.Instance;
        Check(music!=null&&music.Clip==Resources.Load<AudioClip>("Music/WanxiOriginalV2")&&music.Clip.length>10&&music.Playing,"Team-supplied original MP3 is loaded and playing");
        Check(FindObjectsOfType<Wanxi.Demo.WanxiMusic>().Length==1&&music.StartCount==1,"Only one continuous background music player exists");
        Check(typeof(Wanxi.NotebookCurl.NotebookCurlSurface).Assembly.GetName().Name=="Wanxi.NotebookCurl","Paper curl ships as a separate replaceable open-source library");
        yield return Shot("01-home-clock");yield return DeskFocusChecks();
        MenuTap("home-notebook");yield return Until(()=>FindObjectOfType<NotebookMovie>()!=null);
        var notebook=FindObjectOfType<NotebookMovie>();Check(notebook.Book.UsedPrewarmedDesk&&SettingsDeskCache.Generations==1,"Settings reuses desk textures and GPU blur prepared before the click");Check(((RectTransform)notebook.transform).localScale==Vector3.one,"Settings navigation preserves the desk scale for a seamless book handoff");yield return Until(()=>notebook.Playing&&notebook.AnimatedFrames>=8);
        Check(notebook.Busy&&notebook.Progress>0&&notebook.Progress<1&&!GameShell.Instance.Ready,"Opening settings plays the live painted paper curl while blocking input");
        Check(notebook.Book.DeskBridge.Source==Resources.Load<Texture2D>("HomeLayout/desk-layout")&&Mathf.Max(notebook.Book.BookOpacity,notebook.Book.DeskBridge.SourceOpacity)>.999f,"Notebook flight carries the original desk artwork without a translucent book gap");Check(notebook.Realtime&&notebook.Book.Flight>0&&notebook.Book.Flight<1&&FindObjectOfType<UnityEngine.Video.VideoPlayer>()==null,"Settings uses real-time page geometry without a VideoPlayer");
        Check(notebook.Phase=="fly-out"&&Vector2.Distance(notebook.Book.Root.anchoredPosition,notebook.Book.FocusPosition)>20,"Approved notebook flies from the home desk toward the focus position");yield return Shot("02a-notebook-opening");yield return Until(()=>notebook.Book.Flight>.42f);Check(notebook.Book.CleanPlate==Resources.Load<Texture2D>("SettingsBook/desk-clean-plate")&&notebook.Book.DeskBridge.material.GetTexture("_Cutout")==Resources.Load<Texture2D>("SettingsBook/desk-book-cutout"),"Lifting book uses a restored desk plate and notebook-only alpha without moving desk fragments");Check(notebook.Book.BookOpacity==0&&notebook.Book.DeskBridge.SourceOpacity==1&&notebook.Book.DeskBridge.Morph>0,"Flying notebook stays on one continuously morphing surface before landing");Check(notebook.Book.Scatter.Progress>0&&notebook.Book.Scatter.Progress<1&&notebook.Book.Scatter.Offset(3).sqrMagnitude>0,"Other desk objects travel outward during notebook flight");Check(notebook.DeskSound.CueCount==1&&notebook.DeskSound.LastGain<=GameSettings.Data.effects*.201f,"Clearing the desk plays one restrained effects-controlled swish");yield return Shot("02a2-notebook-lift-clean-background");
        yield return Until(()=>notebook.Phase=="cover-open"&&notebook.Book.Angle>30&&notebook.Book.Angle<160);yield return Shot("02a1-cover-opens-around-rings");
        Check(notebook.Book.Flight==1,"Notebook cover unfolds from the matching landed surface without swapping flight layers");yield return MenuReady();Check(!notebook.Busy&&notebook.CompletedFilms==1&&notebook.Failure==null,"Opening movie finishes cleanly before settings input");
        Check(notebook.Book.Scatter.Progress==1&&notebook.Book.Scatter.Offset(9).magnitude>2000,"Open notebook clears all surrounding desk objects beyond the viewport");Check(FindObjectOfType<NotebookMotion>()==null&&FindObjectOfType<NotebookLeaf>()==null,"Old runtime notebook deformation is absent from the active settings page");
        Check(notebook.Book.Flight==1&&notebook.Book.Angle==360&&!notebook.Book.CoverVisible,"Cover finishes behind the page pile before settings become interactive");
        Check(GameArt.ChineseHand==Resources.Load<Font>("Fonts/LXGWWenKaiLite-Regular"),"Chinese handwriting font is bundled with the game");
        foreach(string category in new[]{"display","audio","reading"}){
            var button=GameShell.Instance.Buttons["tab-"+category];var rect=(RectTransform)button.transform;
            Check(rect.anchoredPosition.y>380&&button.GetComponentInChildren<Text>().font==GameArt.ChineseHand,"Top sticky tab uses handwriting: "+category);
        }
        Check(GameShell.Instance.SettingsCategory=="audio","Notebook opens music category");
        SetSlider("music",.28f);SetSlider("effects",.78f);yield return null;
        Check(Mathf.Abs(GameSettings.Data.music-.28f)<.06f&&Mathf.Abs(GameSettings.Data.effects-.78f)<.06f,"Real music and effects sliders update preferences");
        Check(Mathf.Abs(music.Preference-.28f)<.06f,"Music slider controls the supplied original score");
        yield return Shot("02b-settings-audio");
        var boundTop=notebook.Book.BindingTopWorld;var boundBottom=notebook.Book.BindingBottomWorld;
        MenuTap("tab-reading");yield return Until(()=>notebook.Playing&&notebook.AnimatedFrames>=8);
        var turn=FindObjectOfType<NotebookCategoryTurn>();Check(turn.Turning&&turn.Progress>0&&turn.Progress<1&&!GameShell.Instance.Ready,"Category switch plays the live page curl and blocks repeated input");
        Check(Vector3.Distance(boundTop,notebook.Book.BindingTopWorld)<.001f&&Vector3.Distance(boundBottom,notebook.Book.BindingBottomWorld)<.001f&&notebook.Book.Angle>0,"Forward page rotation keeps both ends of the left binding fixed");
        yield return Shot("02b1-category-turn-forward");yield return Until(()=>notebook.Book.Angle>100&&notebook.Book.Angle<175);yield return Shot("02b2-page-turn-at-left-rings");yield return MenuReady();Check(notebook.Sound.CueCount==2&&!notebook.Sound.Playing,"Category film plays one synchronized paper-turn cue and stops it at the end");Check(GameShell.Instance.SettingsCategory=="reading","Top reading tab switches category");SetSlider("textSpeed",1f);Check(GameSettings.Data.textSpeed>.94f,"Scene dwell control updates preference");yield return Shot("02c-settings-reading");
        MenuTap("tab-display");yield return Until(()=>notebook.Playing&&notebook.AnimatedFrames>=8);Check(turn.Turning&&!GameShell.Instance.Ready,"Backward category switch plays its own reversed live curl");yield return Shot("02c1-category-turn-backward");yield return MenuReady();Check(GameShell.Instance.SettingsCategory=="display","Top display tab switches category");MenuTap("reduce-motion");Check(GameSettings.Data.reduceMotion,"Reduced motion can be enabled");MenuTap("tab-audio");yield return MenuReady();Check(!turn.Turning&&GameShell.Instance.SettingsCategory=="audio","Reduced motion category turn completes and restores input");MenuTap("tab-display");yield return MenuReady();MenuTap("reduce-motion");
        bool fullscreen=GameSettings.Data.fullscreen;MenuTap("fullscreen");Check(GameSettings.Data.fullscreen!=fullscreen,"Display mode toggle works");MenuTap("fullscreen");yield return Shot("02d-settings-display");
        var pageSound=notebook.Sound.Clip;var paperSamples=new float[pageSound.samples];Check(pageSound.GetData(paperSamples,0)&&paperSamples.Any(x=>Mathf.Abs(x)>.05f),"Bundled paper turn Foley contains audible samples");
        Check(notebook.Sound.CueCount==3,"Forward and backward category switches each trigger a paper-turn sound");
        Check(notebook.CompletedFilms==3&&notebook.Failure==null,"Open and both category curls complete without geometry errors");
        MenuTap("settings-back");yield return Until(()=>notebook.Playing&&notebook.AnimatedFrames>=8);Check(notebook.Kind=="close"&&notebook.Busy&&!GameShell.Instance.Ready,"Closing settings plays the live notebook closing curl");yield return Shot("02e-notebook-closing");
        yield return Until(()=>notebook.Phase=="fly-back"&&notebook.Book.Flight<.8f);Check(notebook.Book.CoverVisible&&notebook.Book.Flight<1,"Closed notebook flies back to its original desk position");yield return Shot("02e1-notebook-flying-back");yield return Until(()=>notebook.Book.Flight<.001f);Check(notebook.Book.DeskBridge.SourceOpacity==1&&notebook.Book.BookOpacity==0,"Returning notebook restores the exact source pixels before navigation resumes");Check(notebook.Book.Scatter.Progress==0&&notebook.DeskSound.CueCount==2,"Closing the notebook restores every object and plays its return swish");yield return Shot("02e2-seamless-home-handoff");yield return MenuReady();
        MenuTap("start");yield return MenuReady();Check(GameShell.Instance.ActivePage=="chapters","Start opens reusable chapter selection");
        Check(GameShell.Instance.Chapters.chapters.Count(x=>x.playable)==2,"Studio life and preserved flower chapter are both playable");Check(FindObjectsOfType<RawImage>().Any(im=>im.name=="Current storyboard chapter cover"&&im.texture==Resources.Load<Texture2D>("ChapterCovers/flower-chapter")),"Chapter preview uses a selected shot from the new team storyboard");yield return Shot("03-chapter-select");
        BouquetState.TestPriorAffection=false;MenuTap("chapter-flower");yield return SceneReady();var a=StoryboardChapter.Instance;
        Check(Wanxi.Demo.WanxiMusic.Instance==music&&music.StartCount==1&&music.Playing,"Original score continues into the chapter without restarting");
        Check(a.Pager!=null,"Chapter uses imported FancyScrollView Scroller at runtime");Check(a.PanelCount==13,"Chapter has seven layered prologue shots followed by the preserved flower chapter");Check(!a.Buttons.ContainsKey("place-flower"),"Removed reaction page has no placement interaction");
        Check(a.PanelWidth<1120&&StoryboardChapter.PanelSpacing-810*StoryboardChapter.PanelScale>300,"Story cards retain broad warm paper margins and gaps");
        Check(a.Buttons["next"].GetComponent<Image>().sprite==SuppliedIcons.Sprite(DeskIcon.Down)&&a.Buttons["previous"].GetComponent<Image>().sprite==SuppliedIcons.Sprite(DeskIcon.Up),"Wheel navigation uses supplied directional icon artwork");
        Check(!a.Buttons.ContainsKey("insert-bouquet")&&!a.Buttons.ContainsKey("vase-rotate"),"Sofa ending has no flower insertion or vase interaction");
        Check(a.LockedXiaFlower=="freesia","Xia flower is locked from the prior friendship flag");yield return Shot("04-shot01-empty-vase");
        var nav=a.ControlScreen("next");Check(nav.x>20&&nav.x<Screen.width-20&&nav.y>20,"Navigation stays within the window");
        var layers=a.Prologue;
        Check(layers!=null&&layers.VaseY< -700&&layers.XiaBubbleAlpha==0&&layers.LinBubbleAlpha==0,"Layered opening starts with the vase and both portrait bubbles hidden");
        yield return ProgressTo(.30f);Check(a.PanelIndex==0&&layers.VaseY> -50&&!a.CanAdvance,"Wheel raises the empty vase while the vertical pager stays locked");yield return Shot("04b-vase-risen");
        yield return ProgressTo(.66f);Check(layers.LinBubbleAlpha>.99f&&layers.XiaBubbleAlpha==0,"Lin portrait arrives before Xia portrait, matching storyboard numbering");yield return Shot("04c-first-portrait");
        Wheel(1);yield return Until(()=>layers.IsSettled);Check(layers.Progress<.5f&&a.PanelIndex==0,"Upward wheel rewinds the current performance without changing its page");
        yield return CompletePerformance();Check(layers.LinBubbleAlpha>.99f&&layers.XiaBubbleAlpha>.99f,"Both original portrait bubbles finish their separate entrances");yield return Shot("04d-both-portraits");
        Wheel(-1);yield return new WaitForSecondsRealtime(.36f);yield return Shot("04a-scroll-paper-gap");yield return Ready();Check(a.PanelIndex==1,"Completing the vase performance releases vertical paging");
        yield return ProgressTo(.27f);float actorX=layers.WalkX,oldStreet=layers.StreetX;Check(Mathf.Abs(actorX+300)<2&&!a.CanAdvance,"Walking avatars reach their mark before the street moves");yield return Shot("05a-avatars-enter");
        yield return ProgressTo(.62f);Check(Mathf.Abs(layers.WalkX-actorX)<2&&layers.StreetX<oldStreet-250&&a.PanelIndex==1,"Following camera keeps avatars fixed as the street scrolls left");yield return Shot("05b-street-follow");
        Wheel(-1);yield return Until(()=>layers.IsSettled);Check(a.PanelIndex==1&&!a.Moving,"Further wheel input advances the walking shot instead of skipping it");
        yield return CompletePerformance();Check(Mathf.Abs(layers.ShopX-400)<2,"Flower shop arrives from the right before the limiter releases");yield return Shot("05c-flower-shop-arrives");
        yield return AdvanceTo(2);yield return ProgressTo(.30f);Check(LayerAlpha("clerk",2)==0&&LayerAlpha("back-left",2)==0,"Storefront rises before its clerk and customers");yield return Shot("06a-storefront-rises");
        yield return ProgressTo(.62f);Check(LayerAlpha("clerk",2)>.99f&&LayerAlpha("back-left",2)==0,"Clerk rises before the protagonists enter");yield return Shot("06b-clerk-rises");
        yield return CompletePerformance();Check(LayerAlpha("back-left",2)>.99f&&LayerAlpha("back-right",2)>.99f,"Both original rear-view layers enter the flower shop");yield return Shot("06c-customers-arrive");
        yield return AdvanceTo(3);yield return CompletePerformance();yield return Shot("07-front-pop");
        yield return AdvanceTo(4);Check(!layers.FacingFront&&LayerAlpha("back-left",4)>.99f&&LayerAlpha("back-right",4)>.99f,"Relationship shot starts with both backs already present");
        yield return ProgressTo(.39f);Check(layers.ClerkRise==1&&FindObjectsOfType<Text>().Any(t=>t.text.Contains("你们是什么关系")&&t.color.a>.9f),"Clerk rises and asks the approved relationship question");yield return Shot("08a-relationship-question");
        yield return ProgressTo(.56f);Check(layers.LinFacingFront&&!layers.XiaFacingFront&&Mathf.Abs(layers.LinFlipWidth-layers.XiaFlipWidth)>.15f,"Each protagonist turns around her own pivot with staggered timing");yield return Shot("08b-independent-card-turns");yield return ProgressTo(.75f);Check(layers.FacingFront&&layers.HugAmount==0,"Card flip turns the existing back artwork into the original front artwork");yield return Shot("08c-card-turn-front");
        yield return CompletePerformance();Check(layers.HugAmount==1&&FindObjectsOfType<Text>().Any(t=>t.text=="夏熙：其实我们是情侣。"&&t.color.a>.9f),"Hugging pose follows the turn with the approved joke");yield return Shot("08d-hugging-answer");
        yield return AdvanceTo(5);yield return CompletePerformance();yield return Shot("09a-embrace-detail");
        yield return AdvanceTo(6);yield return CompletePerformance();yield return Shot("09b-full-embrace-reaction");
        var pop=layers.Sound.Clip;var popSamples=new float[pop.samples];Check(pop.GetData(popSamples,0)&&popSamples.Any(x=>Mathf.Abs(x)>.03f)&&layers.Sound.CueCount>=12,"Bouncy entrances trigger an audible original soft-pop sound");
        Wheel(1);yield return Until(()=>layers.IsSettled);Check(a.PanelIndex==6&&!a.CanAdvance,"Rewinding a completed shot restores its scroll limiter");yield return CompletePerformance();
        yield return AdvanceTo(7);yield return CompletePerformance();yield return Shot("10-shot06-eight-flowers");
        string[] restyled={"shelf-final","inspection","tabletop","checkout","leaving-front","home-sofa","hand"};foreach(string id in restyled)Check(StoryArt.Texture(id)==Resources.Load<Texture2D>("StoryboardTeam/"+id),"Later chapter preserves approved team-style artwork: "+id);
        foreach(string id in new[]{"shelf-plank","flower-bucket","option-card","label-card","packing-mat","wrapping-papers","foliage","filler","statice","bow"})Check(StoryArt.Texture(id)==Resources.Load<Texture2D>("FloristPolish/"+id),"Florist page uses polished hand-painted asset: "+id);
        var seen=new HashSet<Texture2D>();
        for(int i=0;i<8;i++){
            var hover=Data(a.ControlScreen("flower-"+i));ExecuteEvents.Execute(a.Buttons["flower-"+i].gameObject,hover,ExecuteEvents.pointerEnterHandler);
            Check(a.ShelfMeaningText.Contains(StoryboardChapter.FlowerMeanings[i]),"Shelf hover displays flower meaning "+i);
            if(i==5)yield return Shot("10a-shelf-hover-meaning");
            ExecuteEvents.Execute(a.Buttons["flower-"+i].gameObject,hover,ExecuteEvents.pointerExitHandler);
            Tap("flower-"+i);yield return null;Check(a.PanelIndex==7&&!a.Moving,"Selecting a flower keeps the page still until the player scrolls "+i);Check(a.ShelfMeaningText.Contains(StoryboardChapter.FlowerMeanings[i])&&a.ShelfMeaningText.Contains("已选"),"Selected flower meaning remains visible after the pointer leaves "+i);Wheel(-1);yield return Ready();yield return CompletePerformance();
            string id=StoryboardChapter.FlowerIds[i];
            Check(a.PanelIndex==8&&a.State.mainIndex==i,"Flower can be taken and inspected: "+id);
            Check(a.MeaningText.Contains(StoryboardChapter.FlowerNames[i])&&a.MeaningText.Contains(StoryboardChapter.FlowerMeanings[i]),"Inspection text matches the selected flower "+i);
            var art=StoryArt.Texture("card-"+id);seen.Add(art);Check(art==Resources.Load<Texture2D>("CartoonFlowers/card-"+id)&&StoryArt.Texture("flower-"+id)==Resources.Load<Texture2D>("CartoonFlowers/flower-"+id),"Cartoon flower and its edited matching character reaction are both active "+id);
            var flowerEntry=TeamArt.Get("flower-"+id);Check(flowerEntry!=null&&flowerEntry.crop&&flowerEntry.width==StoryArt.Texture("flower-"+id).width&&flowerEntry.height==StoryArt.Texture("flower-"+id).height,"Cartoon sprite uses its own transparent bounds without stretching "+id);
            Check(a.InspectionArtId=="card-"+id&&FindObjectsOfType<RawImage>().Any(im=>im.name=="Selected flower and two-character reaction"&&im.texture==art),"Actual right picture matches selected flower "+id);
            Check(a.BouquetViews.All(v=>v.Stems.Count==2&&v.Stems[0].name=="flower-"+id&&v.PaintedFlowerCount>=3),"All later bouquets retain a full arrangement of the selected main flower "+i);
            Check(a.LockedXiaFlower=="freesia","Player selection does not change Xia flower "+i);
            yield return Shot("11-inspection-"+id);
            Tap("return-flower");yield return Ready();Check(a.PanelIndex==7&&!a.State.confirmed,"Inspected flower can be returned "+i);
        }
        Check(seen.Count==8,"Eight flower choices use eight independent two-character pictures");
        Tap("flower-5");Wheel(-1);yield return Ready();yield return CompletePerformance();Wheel(-1);yield return null;Check(a.PanelIndex==8&&!a.Moving,"Main flower must be explicitly confirmed");
        Tap("confirm-flower");Check(a.State.confirmed,"Main flower confirmation is recorded");yield return AdvanceTo(9);yield return CompletePerformance();Check(a.ShotNumber==10,"Story continues directly to wrapping after the removed page");yield return Shot("13-arrangement-before");
        string original=a.State.Signature();Drag(a.StemScreen(0),a.FramePoint(9,new Vector2(-125,115)));yield return null;
        Check(a.State.Signature()!=original,"Pointer drag changes individual stem placement");Tap("rotate-stem");Check(Mathf.Abs(a.State.stems[a.SelectedStem].angle)>0,"Rotate changes the selected stem");
        Tap("decoration-1");Check(a.State.decorations==2,"Baby breath can be added");Tap("decoration-1");Check(a.State.decorations==0,"Baby breath can be withdrawn");
        Tap("decoration-0");Tap("decoration-2");Tap("clear-decorations");Check(a.State.decorations==0,"Supplied bin icon clears optional bouquet decorations");
        Tap("reset-arrangement");Check(a.State.Signature()==original,"Reset restores the original flower arrangement");
        for(int paper=0;paper<3;paper++){Tap("paper-"+paper);Check(a.State.paperIndex==paper&&a.BouquetViews.All(v=>v.PaperIndex==paper),"Paper reaches every bouquet renderer "+paper);}
        Tap("rotate-stem");for(int d=0;d<4;d++)Tap("decoration-"+d);Check(a.State.decorations==15,"All four finishing choices combine independently");
        Tap("confirm-arrangement");yield return new WaitForSecondsRealtime(.7f);
        Check(!FindObjectsOfType<RectTransform>().Any(t=>t.name.StartsWith("stem-handle-")),"Packed flowers cannot be accidentally dragged out of their wrapping");int packedInteractions=a.CompletedInteractions;Tap("confirm-arrangement");Check(a.CompletedInteractions==packedInteractions,"Clicking the finished pack button does not count a second confirmation");
        Tap("paper-1");Check(!a.State.arranged&&!a.CanAdvance&&FindObjectsOfType<RectTransform>().Any(t=>t.name.StartsWith("stem-handle-")),"Changing paper reopens the arrangement and restores dragging");Tap("paper-2");Tap("confirm-arrangement");yield return new WaitForSecondsRealtime(.7f);
        Check(a.State.arranged,"Packing requires active confirmation");Check(a.BouquetViews.All(v=>v.FrontPaperHeight>=330),"Front paper extends over the lower bouquet");Check(a.BouquetViews[0].VisibleStemFloor>=50&&a.BouquetViews[2].VisibleStemFloor>=50,"Packed preview and held bouquet conceal the lower stems and leaves");
        string signature=a.State.Signature();yield return Shot("14-arrangement-packed");
        yield return AdvanceTo(10);yield return ProgressTo(.55f);Check(a.PanelIndex==10&&!a.CanAdvance,"Checkout remains limited while the wheel closes the wrapping paper");yield return Shot("15a-checkout-wheel-wrapping");yield return CompletePerformance();Check(a.BouquetViews.Take(3).All(v=>v.VisibleStemFloor>=50),"Wheel packing finishes with all wrapped renderers concealing their lower stems");Check(a.State.Signature()==signature,"Packing retains the actual flower and paper choices");yield return Shot("15-checkout-wrapped");
        yield return AdvanceTo(11);yield return CompletePerformance();Check(a.State.Signature()==signature,"Chatting departure retains the selected bouquet in Xia hands");yield return Shot("16-leaving-held-bouquet");
        yield return AdvanceTo(12);yield return ProgressTo(.55f);Wheel(1);yield return Until(()=>a.WheelSettled);Check(a.PanelIndex==12&&!a.CanAdvance,"Late-story wheel motion rewinds inside the current page");yield return CompletePerformance();Check(a.Completed&&a.State.Signature()==signature,"Quiet sofa ending completes without an insertion action");yield return Shot("17-sofa-ending");
        Tap("finish");yield return MenuReady();Check(GameShell.Instance.ActivePage=="home"&&Mathf.Abs(GameSettings.Data.music-.28f)<.06f,"Returns home with settings retained");Check(OpeningSequence.Instance.Finished,"Returning home does not replay opening");
        Check(Wanxi.Demo.WanxiMusic.Instance==music&&music.StartCount==1,"Returning home preserves the same music playback session");Check(FindObjectOfType<HomeArrivalSound>().PlayedCount==0,"Returning home does not replay object entrance sounds");
        BouquetState.TestPriorAffection=true;MenuTap("start");yield return MenuReady();MenuTap("chapter-flower");yield return SceneReady();Check(StoryboardChapter.Instance.LockedXiaFlower=="red-tulip","Prior affection still locks the alternate Xia flower");
        StoryboardChapter.Instance.GoHome();yield return MenuReady();yield return StudioLifeChecks();
        Finish();
    }
    IEnumerator MenuReady(){yield return null;yield return Until(()=>GameShell.Instance!=null&&GameShell.Instance.Ready&&SceneManager.GetActiveScene().name=="MainMenu");yield return new WaitForSecondsRealtime(.08f);}
    bool capturedChapterIntro;
    IEnumerator SceneReady(){
        yield return Until(()=>SceneManager.GetActiveScene().name=="FlowerShop"&&StoryboardChapter.Instance!=null);
        var a=StoryboardChapter.Instance;var intro=a.Intro;
        if(intro!=null&&!intro.Finished){
            intro.ManualPreview=true;intro.SetPreview(0);Check(!a.Ready&&intro.PenProgress==0&&intro.PaperProgress==0,"Chapter 02 starts with black screen and blocks story input");
            if(!capturedChapterIntro)yield return Shot("chapter-intro-00-black");
            intro.SetPreview(1.8f);Check(intro.PenProgress>0&&intro.PenProgress<1&&intro.PaperProgress==1&&intro.WritingSound.Envelope>.9f,"Supplied chapter lettering writes with pencil audio timing");
            if(!capturedChapterIntro)yield return Shot("chapter-intro-01-writing");
            intro.SetPreview(3.6f);Check(intro.PenProgress==1&&intro.WritingSound.Envelope==0,"Chapter title completes before its transition to story");
            if(!capturedChapterIntro)yield return Shot("chapter-intro-02-complete");
            intro.Complete();capturedChapterIntro=true;Check(intro.Finished&&intro.WritingSound.Envelope==0,"Chapter intro skip and completion stop the pencil sound");
        }
        yield return Ready();
    }
    IEnumerator Ready(){yield return null;yield return Until(()=>StoryboardChapter.Instance!=null&&StoryboardChapter.Instance.Ready);yield return new WaitForSecondsRealtime(.08f);}
    IEnumerator Until(Func<bool> predicate){float end=Time.realtimeSinceStartup+15;while(!predicate()&&Time.realtimeSinceStartup<end)yield return null;if(!predicate())throw new Exception("Wait condition timed out");}
    float LayerAlpha(string id,int panel){return FindObjectsOfType<RawImage>(true).First(im=>im.name=="Team painting / "+id&&im.GetComponentsInParent<RectTransform>(true).Any(t=>t.name=="Shot "+(panel+1))).color.a;}
    IEnumerator ProgressTo(float progress){var a=StoryboardChapter.Instance;float speed=a.PanelIndex==1?.075f:.22f;Wheel((a.WheelTarget-progress)/speed);yield return Until(()=>a.WheelSettled);}
    IEnumerator CompletePerformance(){yield return ProgressTo(1);yield return Until(()=>StoryboardChapter.Instance.WheelSettled);if(StoryboardChapter.Instance.PanelIndex<7)yield return Until(()=>StoryboardChapter.Instance.Prologue.Released);else yield return Until(()=>StoryboardChapter.Instance.Aftermath.Released);}
    IEnumerator AdvanceTo(int index){var a=StoryboardChapter.Instance;yield return Until(()=>a.CanAdvance);Wheel(-1);yield return Ready();Check(a.PanelIndex==index,"Wheel snaps to panel "+index);}
    void MenuTap(string key){Click(GameShell.Instance.ControlScreen(key));}
    void Tap(string key){Click(StoryboardChapter.Instance.ControlScreen(key));}
    static PointerEventData Data(Vector2 p){var d=new PointerEventData(EventSystem.current){position=p,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(d,hits);if(hits.Count==0)throw new Exception("Nothing hit at "+p);d.pointerCurrentRaycast=hits[0];d.pointerPressRaycast=hits[0];return d;}
    static void Click(Vector2 p){var d=Data(p);var go=ExecuteEvents.GetEventHandler<IPointerClickHandler>(d.pointerCurrentRaycast.gameObject);if(go==null)throw new Exception("No click target at "+p);ExecuteEvents.Execute(go,d,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,d,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(go,d,ExecuteEvents.pointerClickHandler);}
    static void Wheel(float delta){var d=Data(new Vector2(Screen.width*.5f,Screen.height*.5f));d.scrollDelta=new Vector2(0,delta);ExecuteEvents.ExecuteHierarchy(d.pointerCurrentRaycast.gameObject,d,ExecuteEvents.scrollHandler);}
    static void Drag(Vector2 start,Vector2 end){var d=Data(start);var go=ExecuteEvents.GetEventHandler<IDragHandler>(d.pointerCurrentRaycast.gameObject);if(go==null)throw new Exception("No drag target");ExecuteEvents.Execute(go,d,ExecuteEvents.pointerDownHandler);for(int i=1;i<=15;i++){d.position=Vector2.Lerp(start,end,i/15f);ExecuteEvents.Execute(go,d,ExecuteEvents.dragHandler);}ExecuteEvents.Execute(go,d,ExecuteEvents.pointerUpHandler);}
    void SetSlider(string key,float value){var d=Data(GameShell.Instance.SliderScreen(key,value));var go=GameShell.Instance.Sliders[key].gameObject;ExecuteEvents.Execute(go,d,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,d,ExecuteEvents.dragHandler);ExecuteEvents.Execute(go,d,ExecuteEvents.pointerUpHandler);}
    IEnumerator Shot(string name){yield return null;Canvas.ForceUpdateCanvases();var cam=Camera.main;var old=cam.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tx=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tx.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),tx.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=active;Destroy(rt);Destroy(tx);}
    void Check(bool passed,string label){if(passed)report.checks.Add(label);else report.failures.Add(label);}
    void Finish(){if(done)return;done=true;report.passed=report.failures.Count==0;File.WriteAllText(Path.Combine(output,"runtime-report.json"),JsonUtility.ToJson(report,true));Debug.Log("WANXI_STORYBOARD_QA "+report.passed+" checks="+report.checks.Count+" failures="+report.failures.Count);Application.Quit(report.passed?0:2);}
    static string Argument(string key){var args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]==key)return args[i+1];return null;}
 }
}

