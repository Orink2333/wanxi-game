using UnityEngine;
using UnityEngine.UI;
using Wanxi.Game;
namespace Wanxi.Flowers {
 public sealed class FlowerPuppet {
  public RectTransform root,head,arm;
  readonly bool xi;RawImage art;
  public FlowerPuppet(FlowerShop app,Transform parent,bool isXi,Vector2 position){xi=isXi;root=app.Rect(isXi?"Xia Xi illustration":"Lin Wan illustration",parent,position,new Vector2(320,470));var texture=GameArt.Texture(isXi?"xi":"wan");art=GameArt.Picture("character art",root,isXi?"xi":"wan",new Vector2(0,35),new Vector2(470f*texture.width/texture.height,470));head=art.rectTransform;arm=app.Rect("pose anchor",root,Vector2.zero,Vector2.one);}
  public void Pose(float near){root.localEulerAngles=new Vector3(0,0,(xi?1:-1)*near*1.5f);}
  public void Blush(float value){art.color=Color.Lerp(Color.white,new Color(1,.94f,.96f,1),value*.55f);}
 }
}
