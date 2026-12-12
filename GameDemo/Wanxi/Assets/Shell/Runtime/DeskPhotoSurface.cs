using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 // Full transparent originals, including every painted edge; no homepage UV crops.
 public sealed class DeskPhotoSurface:MaskableGraphic {
  public Texture Source {get;private set;}public override Texture mainTexture=>Source;
  public int PhotoIndex {get;private set;}
  public float Progress {get;private set;}
  public float OriginalAspect=>Source.width/(float)Source.height;
  public bool UsesFullImage=>true;
  Texture2D[] originals;
  Material paperEdge;
  static readonly Vector2[] centers={new Vector2(566.25f,185.5f),new Vector2(1392.75f,458)};
  static readonly Vector2[] uv={new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),new Vector2(0,0)};
  public void Initialize(){originals=new[]{Resources.Load<Texture2D>("HomePhotos/black-photo"),Resources.Load<Texture2D>("HomePhotos/red-photo")};paperEdge=new Material(Resources.Load<Shader>("HomeLayout/PaperEdge"));material=paperEdge;Select(0);}
  public void Select(int index){PhotoIndex=index;Source=originals[index];SetMaterialDirty();SetVerticesDirty();}
  public void SetProgress(float t){Progress=t;SetVerticesDirty();}
  protected override void OnDestroy(){if(paperEdge!=null)Destroy(paperEdge);base.OnDestroy();}
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();if(Source==null)return;
   var p=centers[PhotoIndex];var home=new Vector2((p.x-920)*1600/1840,(517.5f-p.y)*1600/1840);
   var center=Vector2.Lerp(home,Vector2.zero,Progress)+new Vector2(0,Mathf.Sin(Progress*Mathf.PI)*32);
   float height=Mathf.Lerp(PhotoIndex==0?284:264,610,Progress),width=height*OriginalAspect;
   // Original PNGs already contain a slight tilt. Counter-rotate the complete image at focus.
   var rotation=Quaternion.Euler(0,0,Mathf.Lerp(PhotoIndex==0?-3.7f:0,PhotoIndex==0?8:-9,Progress));
   for(int i=0;i<4;i++){var v=UIVertex.simpleVert;var local=new Vector2((uv[i].x-.5f)*width,(uv[i].y-.5f)*height);v.position=(Vector3)center+rotation*(Vector3)local;v.uv0=uv[i];v.color=Color.white;vh.AddVert(v);}vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
  }
 }
}
