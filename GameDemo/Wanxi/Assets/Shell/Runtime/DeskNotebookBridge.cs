using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 // Carry the exact original desk pixels until the approved full notebook becomes visible.
 public sealed class DeskNotebookBridge:MaskableGraphic {
  public Texture Source;public override Texture mainTexture=>Source;
  public float SourceOpacity {get;private set;}=1;
  public float Departure {get;private set;}
  public float Morph {get;private set;}
  readonly Vector2[] pixels=new Vector2[4];
  readonly Vector2[] positions=new Vector2[4];
  static readonly Vector2[] final={new Vector2(-400,373),new Vector2(280,373),new Vector2(280,-373),new Vector2(-400,-373)};
  static readonly Vector2[] targetUV={new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),new Vector2(0,0)};
  public void SetPose(RectTransform destination,float t,float opacity){
   Departure=t;SourceOpacity=opacity;Morph=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.005f,.16f,t));material.SetFloat("_Morph",Morph);
   var origin=new Vector2(273.925f,44);var homeCenter=new Vector2((origin.x-920)*1600/1840,(517.5f-origin.y)*1600/1840);var center=(Vector2)transform.InverseTransformPoint(destination.position);
   for(int i=0;i<4;i++){var local=final[i];pixels[i]=origin+new Vector2(.75f*local.x+.225f*local.y,.09375f*local.x-.75f*local.y);var home=new Vector2((pixels[i].x-920)*1600/1840,(517.5f-pixels[i].y)*1600/1840);positions[i]=center+Vector2.Lerp(home-homeCenter,local,t);}SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();for(int i=0;i<4;i++){var v=UIVertex.simpleVert;v.position=positions[i];v.color=new Color(1,1,1,SourceOpacity);v.uv0=new Vector2(pixels[i].x/1840,1-pixels[i].y/1035);v.uv1=targetUV[i];vh.AddVert(v);}vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);}
 }
}
