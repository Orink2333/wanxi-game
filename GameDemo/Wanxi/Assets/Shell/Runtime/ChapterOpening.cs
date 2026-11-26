using System;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class ChapterOpening:MonoBehaviour {
    public bool Finished {get;private set;}
    public bool ManualPreview {get;set;}
    public float PenProgress {get;private set;}
    public float PaperProgress {get;private set;}
    public OpeningWritingSound WritingSound {get;private set;}
    CanvasGroup group;Image backdrop;Material ink;Action completed;float began;RectTransform root;
    float WriteDuration=>GameSettings.Data.reduceMotion?.45f:2.65f;
    public void Build(Transform parent,Action onFinished){
        completed=onFinished;ManualPreview=GameSettings.Testing;
        root=GameArt.Rect("Chapter 02 opening",parent,Vector2.zero,Vector2.zero);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.sizeDelta=Vector2.zero;
        group=root.gameObject.AddComponent<CanvasGroup>();backdrop=root.gameObject.AddComponent<Image>();backdrop.color=Color.black;
        var skip=root.gameObject.AddComponent<Button>();skip.transition=Selectable.Transition.None;skip.onClick.AddListener(()=>{if(Time.unscaledTime-began>.65f)Complete();});
        var title=GameArt.Picture("Supplied CHAPTER 2 artwork",root,"chapter_2",Vector2.zero,new Vector2(1600,900));
        ink=new Material(Shader.Find("Wanxi/ChapterWriting"));ink.SetTexture("_Timing",Resources.Load<Texture2D>("GameConfig/Chapter2StrokeTiming"));title.material=ink;
        WritingSound=gameObject.AddComponent<OpeningWritingSound>();WritingSound.Initialize();began=Time.unscaledTime;SetPreview(0);
    }
    public void SetPreview(float elapsed){
        PaperProgress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.75f,elapsed));
        backdrop.color=Color.Lerp(Color.black,GameArt.Hex("F9F1E5"),PaperProgress);
        PenProgress=Mathf.Clamp01((elapsed-.78f)/WriteDuration);ink.SetFloat("_Progress",PenProgress);
        WritingSound.SetTimeline(elapsed-.60f,WriteDuration,!ManualPreview);
        group.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(WriteDuration+1.30f,WriteDuration+1.90f,elapsed));
    }
    public void Complete(){if(Finished)return;SetPreview(10);Finished=true;root.gameObject.SetActive(false);completed?.Invoke();}
    void Update(){if(Finished||ManualPreview)return;float elapsed=Time.unscaledTime-began;SetPreview(elapsed);if(elapsed>WriteDuration+1.90f)Complete();}
    void OnDestroy(){if(ink!=null)Destroy(ink);}
 }
}
