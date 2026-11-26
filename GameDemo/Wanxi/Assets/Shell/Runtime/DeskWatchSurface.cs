using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 public sealed class DeskWatchSurface:MaskableGraphic {
  public Texture Source;public override Texture mainTexture=>Source;
  public float Progress {get;private set;}
  static readonly Vector2[] asset={new Vector2(810,0),new Vector2(1045,0),new Vector2(1045,1035),new Vector2(810,1035)};
  public static Vector2 SourcePixel(Vector2 p)=>new Vector2(1262.4f,561.7f)+new Vector2(.53562f*(p.x-920)-.19495f*(p.y-22),.19495f*(p.x-920)+.53562f*(p.y-22));
  public static Vector2 Home(Vector2 p){var v=SourcePixel(p);return new Vector2((v.x-920)*1600/1840,(517.5f-v.y)*1600/1840);}
  public static Vector2 Focus(Vector2 p)=>new Vector2((p.x-927.5f)*.657f,(517.5f-p.y)*.657f+10);
  public static Vector2 Position(Vector2 p,float t)=>Vector2.Lerp(Home(p),Focus(p),t)+new Vector2(0,Mathf.Sin(t*Mathf.PI)*40);
  public void SetProgress(float p){Progress=p;material.SetFloat("_Progress",p);SetVerticesDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();for(int i=0;i<4;i++){var p=asset[i];var source=SourcePixel(p);var v=UIVertex.simpleVert;v.position=Position(p,Progress);v.uv0=new Vector2(source.x/1840,1-source.y/1035);v.uv1=new Vector2(p.x/1840,1-p.y/1035);v.color=Color.white;vh.AddVert(v);}vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);}
 }
}
