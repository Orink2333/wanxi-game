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
  // Integrate unit tangents from the binding. Adjacent columns retain their
  // arc length while the loose corner trails the hand, then relaxes on landing.
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   const int columns=52, rows=18;
   Rect r=rectTransform.rect;
   float curl=Mathf.Sin(angle*.5f);
   float step=r.width/columns;
   for(int y=0;y<=rows;y++){
    float v=y/(float)rows, across=v-.5f;
    float run=0, depth=0;
    for(int x=0;x<=columns;x++){
     float u=x/(float)columns;
     float s=Mathf.Max(0,(x-.5f)/columns);
     float bend=angle+curl*(1.18f*(s-.42f)+.34f*across*(.35f+s)+.18f*Mathf.Sin(s*Mathf.PI));
     float normal=Mathf.Cos(bend);
     if(x>0){run+=step*normal;depth+=step*Mathf.Sin(bend);}
     float perspective=3150/(3150-depth);
     float px=r.xMin+run*perspective;
     float py=Mathf.Lerp(r.yMin,r.yMax,v)*perspective+curl*u*u*(14-26*across);
     var t=uv.min+new Vector2(back?1-u:u,v)*uv.size;
     float shade=1-curl*(.19f*(1-Mathf.Abs(normal))+.09f*(1-u)+(back?.04f:0));
     float gleam=.075f*curl*Mathf.Pow(Mathf.Max(0,Mathf.Cos(bend-1.13f)),18);
     vh.AddVert(new Vector3(px,py,0),new Color(shade+gleam,shade+.86f*gleam,shade+.65f*gleam,1)*color,t);
     if(x==0||y==0||(normal<0)!=back)continue;
     int n=y*(columns+1)+x;
     vh.AddTriangle(n,n-1,n-columns-2);vh.AddTriangle(n,n-columns-2,n-columns-1);
    }
   }
   VertexCount=vh.currentVertCount;
  }
 }
}
