// Localized GPU reveal and grid coverage adapted from vape/ScratchCard.
// MIT (c) 2023 Artem Sokolov. See Assets/ThirdParty/ScratchCard/LICENSE.md.
using System;
using System.Collections.Generic;
using ScratchCard;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class StudioDrawing:ScratchCardMask,IPointerDownHandler,IDragHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler {
  public StudioChapter Chapter;RectTransform pencil;
  public bool Pressed {get;private set;}
  public int SegmentCount=>points.Count;
  public Texture RevealTexture=>mask;
  public Vector2 LastUV {get;private set;}
  readonly List<Vector2> points=new List<Vector2>();
  ScratchCardGrid grid;RenderTexture mask,scratch;Material painting,brush,pencilInk,paperPatch;RectTransform paper;Vector2 previous;bool inside,ready;
  const float Radius=.105f;
  public void Build(StudioChapter chapter,RawImage board,Rect artRect){
   Chapter=chapter;paper=(RectTransform)transform;revealedAt=.50f;
   BuildPencil(board);
   grid=ScratchCardGrid.Generate(paper.rect,new Vector2(.12f,.12f),4,default);
   mask=CreateMask();scratch=CreateMask();Clear(mask,Color.black);Clear(scratch,Color.black);
   painting=new Material(Shader.Find("Wanxi/StudioDrawing"));painting.SetTexture("_Reveal",mask);
   brush=new Material(Shader.Find("Wanxi/StudioPencilBrush"));brush.SetFloat("_Radius",Radius);brush.SetFloat("_Aspect",paper.rect.width/paper.rect.height);
   var image=GetComponent<RawImage>();image.texture=board.texture;image.material=painting;
   painting.SetVector("_ArtRect",new Vector4(artRect.x,artRect.y,artRect.width,artRect.height));
   ready=true;
   if(Chapter.State.sketchPoints!=null&&Chapter.State.sketchPoints.Length>0){
    foreach(var p in Chapter.State.sketchPoints){if(p.x<0){points.Add(p);continue;}var prev=points.Count>0?points[points.Count-1]:p;Paint(prev.x<0?p:prev,p);points.Add(p);}
   }else if(Chapter.State.strokes==2){Clear(mask,Color.white);}
  }
  void BuildPencil(RawImage board) {
   var shader = Resources.Load<Shader>("StudioLife/DrawingPencil");
   pencilInk = new Material(shader);
   paperPatch = new Material(shader);
   paperPatch.SetFloat("_Patch", 1f);
   var crop = new Rect(1092f/1672, 147f/941, 350f/1672, 246f/941);
   var size = board.rectTransform.sizeDelta;
   var origin = (crop.center - Vector2.one * .5f) * size;
   var clean = Layer("Paper at the resting pencil position", paperPatch);
   clean.rectTransform.anchoredPosition = origin;
   var image = Layer("Drawing pencil", pencilInk);
   pencil = image.rectTransform;
   var tip = new Vector2(1152f/1672, 1f - 591f/941);
   pencil.pivot = (tip - crop.min) / crop.size;
   pencil.anchoredPosition = (tip - Vector2.one * .5f) * size;

   RawImage Layer(string name, Material material) {
    var graphic = GameArt.Rect(name, board.transform.parent, origin, crop.size * size).gameObject.AddComponent<RawImage>();
    graphic.texture = board.texture;
    graphic.uvRect = crop;
    graphic.material = material;
    graphic.raycastTarget = false;
    return graphic;
   }
  }
  Vector2 PaperPosition(Vector2 uv) => paper.anchoredPosition + (uv - Vector2.one * .5f) * paper.sizeDelta;
  static RenderTexture CreateMask(){var t=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};t.Create();return t;}
  static void Clear(RenderTexture t,Color color){var old=RenderTexture.active;RenderTexture.active=t;GL.Clear(false,true,color);RenderTexture.active=old;}
  public override float GetRevealProgress()=>grid.Valid?grid.GetVisitedPercent():0;
  bool Allowed=>ready&&Chapter.InteractiveReady&&Chapter.PageIndex==2;
  bool UV(PointerEventData e,out Vector2 p){RectTransformUtility.ScreenPointToLocalPointInRectangle(paper,e.position,e.pressEventCamera??Camera.main,out var local);p=(local-paper.rect.min)/paper.rect.size;return p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;}
  public void OnPointerDown(PointerEventData e){if(!Allowed||e.button!=PointerEventData.InputButton.Left||!UV(e,out var uv))return;Pressed=true;previous=uv;points.Add(new Vector2(-1,-1));DrawTo(uv);}
  public void OnDrag(PointerEventData e){if(!Pressed||!Allowed)return;if(UV(e,out var uv)){DrawTo(uv);}else {previous=new Vector2(-1,-1);}}
  public void OnPointerUp(PointerEventData e){if(!Pressed)return;Pressed=false;Chapter.SaveDrawing(points.ToArray(),GetRevealProgress());}
  void DrawTo(Vector2 uv){if(previous.x<0)previous=uv;Paint(previous,uv);points.Add(uv);previous=LastUV=uv;Chapter.PencilMoved();
   if(pencil!=null){pencil.anchoredPosition=PaperPosition(uv);pencil.localRotation=Quaternion.Euler(0,0,Mathf.Clamp((uv.x-.5f)*6,-3,3));}
   OnRevealProgressChanged();Chapter.DrawingProgress(GetRevealProgress());
  }
  void Paint(Vector2 a,Vector2 b){brush.SetVector("_Segment",new Vector4(a.x,a.y,b.x,b.y));Graphics.Blit(mask,scratch,brush);var swap=mask;mask=scratch;scratch=swap;painting.SetTexture("_Reveal",mask);
   int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)*80));for(int n=0;n<=steps;n++){var p=Vector2.Lerp(a,b,n/(float)steps);for(int y=0;y<grid.Height;y++)for(int x=0;x<grid.Width;x++){var c=new Vector2((x+.5f)/grid.Width,(y+.5f)/grid.Height)-p;c.x*=paper.rect.width/paper.rect.height;if(c.sqrMagnitude<Radius*Radius*.8f)grid.SetVisited(x,y,true);}}
  }
  public void OnPointerEnter(PointerEventData e){inside=true;}
  public void OnPointerExit(PointerEventData e){inside=false;}
  void Update(){if(Pressed&&!Allowed){Pressed=false;Chapter.SaveDrawing(points.ToArray(),GetRevealProgress());}if(!GameSettings.Testing&&inside&&!Pressed&&Allowed&&UV(new PointerEventData(EventSystem.current){position=Input.mousePosition},out var uv)&&pencil!=null)pencil.anchoredPosition=Vector2.Lerp(pencil.anchoredPosition,PaperPosition(uv),1-Mathf.Exp(-18*Time.unscaledDeltaTime));}
  void OnDestroy(){foreach(var t in new[]{mask,scratch})if(t!=null){t.Release();Destroy(t);}if(painting!=null)Destroy(painting);if(brush!=null)Destroy(brush);if(pencilInk!=null)Destroy(pencilInk);if(paperPatch!=null)Destroy(paperPatch);}
 }
}
