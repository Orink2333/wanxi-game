using System;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 // A warm paper glow with small pencil rays, rather than a written tutorial or modern HUD.
 public sealed class StudioAttentionCue:MaskableGraphic {
  public Func<bool> Available;
  public float Visibility {get;private set;}
  float pulse;
  protected override void OnEnable(){base.OnEnable();raycastTarget=false;}
  void Update(){bool active=Available?.Invoke()??false;float goal=active?1:0;Visibility=Mathf.MoveTowards(Visibility,goal,Time.unscaledDeltaTime*(active?3:7));pulse=GameSettings.Data.reduceMotion?.65f:.5f+.5f*Mathf.Sin(Time.unscaledTime*2.5f);SetVerticesDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();if(Visibility<.001f)return;var radius=rectTransform.rect.size*.5f;float breath=GameSettings.Data.reduceMotion?1:.96f+.055f*pulse;
   const int count=48;var bright=new Color(1,.91f,.67f,Visibility*(.14f+.13f*pulse));vh.AddVert(Vector2.zero,bright,Vector2.zero);
   for(int n=0;n<=count;n++){float a=n*Mathf.PI*2/count;vh.AddVert(new Vector2(Mathf.Cos(a)*radius.x,Mathf.Sin(a)*radius.y)*breath,new Color(1,.94f,.78f,0),Vector2.zero);if(n>0)vh.AddTriangle(0,n,n+1);}
   // Only short marks at the corners: leave the artwork itself unobscured.
   for(int i=0;i<6;i++){float angle=(25+i*60)*Mathf.Deg2Rad;var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));var a=Vector2.Scale(direction,radius)*(.68f+.025f*pulse);var b=Vector2.Scale(direction,radius)*(.79f+.045f*pulse);Line(vh,a,b,new Color(.57f,.40f,.24f,Visibility*(.30f+.30f*pulse)));}
  }
  static void Line(VertexHelper vh,Vector2 a,Vector2 b,Color tint){int i=vh.currentVertCount;var d=(b-a).normalized;var side=new Vector2(-d.y,d.x)*1.25f;vh.AddVert(a-side,tint,Vector2.zero);vh.AddVert(a+side,tint,Vector2.zero);vh.AddVert(b+side,tint,Vector2.zero);vh.AddVert(b-side,tint,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
 }
}
