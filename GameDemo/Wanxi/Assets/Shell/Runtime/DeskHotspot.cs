using UnityEngine;
namespace Wanxi.Game {
 // Ignore empty corners of the bounding rectangle, so nearby photos remain unobstructed.
 public sealed class DeskHotspot:MonoBehaviour,ICanvasRaycastFilter {
  public RectTransform Desk;public HomeLayout.Region Region;
  public bool IsRaycastLocationValid(Vector2 screen,Camera camera){
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(Desk,screen,camera,out var p))return false;
   return Region.Contains(new Vector2(p.x*1840/1600+920,517.5f-p.y*1840/1600));
  }
 }
}
