using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
 // Each piece samples only its owned pixels from the team's original desk painting.
 public sealed class DeskScatter:MonoBehaviour {
  public float Progress {get;private set;}
  public Material Painting {get;private set;}
  RawImage illustration;
  readonly Vector4[] offsets=new Vector4[14];
  public void Build(Transform parent,int liftedId=1){
   var image=GameArt.Rect("Desk objects clearing around the notebook",parent,Vector2.zero,new Vector2(1600,900)).gameObject.AddComponent<RawImage>();
   illustration=image;
   image.texture=SettingsDeskCache.Home??Resources.Load<Texture2D>("HomeLayout/desk-layout");image.raycastTarget=false;Painting=new Material(Shader.Find("Wanxi/DeskScatter"));Painting.SetTexture("_Headphones", Resources.Load<Texture2D>("HomeObjects/headphones"));
            Painting.SetTexture("_Owners",Resources.Load<Texture2D>("GameConfig/DeskObjectOwners"));Painting.SetTexture("_CleanDesk",SettingsDeskCache.Clean);Painting.SetFloat("_LiftedId",liftedId);image.material=Painting;SetProgress(0);
  }
  public void SetVisible(bool visible) => illustration.enabled = visible;
  public void SetLifted(int id){Painting.SetFloat("_LiftedId",id);}
  public Vector2 Offset(int i)=>new Vector2(offsets[i].x*1600,offsets[i].y*900);
  public void SetProgress(float p){
   Progress=Mathf.Clamp01(p);
   for(int i=0;i<HomeLayout.Regions.Length;i++){
    var r=HomeLayout.Regions[i];Vector2 center=Vector2.zero;foreach(var v in r.points)center+=v;center/=r.points.Length;
    // Keep overlapping cutouts together: never reveal an invented hole in the tablet beneath the rabbit.
    int cluster=i==5||i==6||i==7||i==12?0:i==2||i==3||i==4?1:i==1?2:3;
    var direction=(cluster==0?new Vector2(-1,-.24f):cluster==1?new Vector2(.65f,1):cluster==2?new Vector2(-.75f,1):new Vector2(1,-.38f)).normalized;
    float delay=cluster*.025f,t=Mathf.Clamp01((Progress-delay)/(1-delay));float eased=t*t*t*(t*(t*6-15)+10);
    var delta=direction*(2300*eased);offsets[i]=new Vector4(delta.x/1600,delta.y/900,0,0);
   }
   Painting.SetVectorArray("_Offsets",offsets);Painting.SetFloat("_Progress",Progress);
  }
  void OnDestroy(){if(Painting!=null)Destroy(Painting);}
 }
}
