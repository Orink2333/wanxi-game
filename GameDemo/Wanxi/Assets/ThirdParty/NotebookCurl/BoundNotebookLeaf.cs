// Part of the replaceable NotebookCurl library, LGPL-3.0.
// 2026-11-24: ring-bound single-leaf rendering for the approved notebook.
// Every vertex on the left binding remains fixed. A full turn folds the leaf behind the pile.
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.NotebookCurl {
 public sealed class BoundNotebookLeaf:MaskableGraphic {
  Texture image;Rect uv;float angle;bool back;
  public override Texture mainTexture=>image??Texture2D.whiteTexture;
  public int GeometryUpdates {get;private set;}
  public int VertexCount {get;private set;}
  public float AngleDegrees=>angle*Mathf.Rad2Deg;
  public Vector2 BindingTop=>new Vector2(rectTransform.rect.xMin,rectTransform.rect.yMax);
  public Vector2 BindingBottom=>new Vector2(rectTransform.rect.xMin,rectTransform.rect.yMin);
  public void SetPaper(Texture texture,Rect source,float degrees,bool backside){image=texture;uv=source;angle=degrees*Mathf.Deg2Rad;back=backside;GeometryUpdates++;SetVerticesDirty();SetMaterialDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();if((Mathf.Cos(angle)<0)!=back){VertexCount=0;return;}
   const int columns=48,rows=12;var rect=rectTransform.rect;float wave=Mathf.Sin(angle*.5f)*.12f;
   for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++){
    float u=x/(float)columns,v=y/(float)rows;float bend=angle+wave*u*u;float z=-u*rect.width*Mathf.Sin(bend);float perspective=1/(1-z/6500);
    float px=rect.xMin+u*rect.width*Mathf.Cos(bend)*perspective;
    float py=Mathf.Lerp(rect.yMin,rect.yMax,v)*perspective;
    var t=new Vector2(back?1-u:u,v);t=uv.min+t*uv.size;float shade=back?.98f-.025f*Mathf.Abs(Mathf.Sin(bend)):1-.035f*Mathf.Abs(Mathf.Sin(bend))*u;
    vh.AddVert(new Vector3(px,py,0),new Color(shade,shade,shade,1)*color,t);
    if(x>0&&y>0){int n=y*(columns+1)+x;vh.AddTriangle(n,n-1,n-columns-2);vh.AddTriangle(n,n-columns-2,n-columns-1);}
   }
   VertexCount=vh.currentVertCount;
  }
 }
}
