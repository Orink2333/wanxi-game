using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Wanxi.Game {
 // Ignore empty corners of the bounding rectangle, so nearby photos remain unobstructed.
 public sealed class DeskHotspot:MonoBehaviour,ICanvasRaycastFilter, IPointerEnterHandler, IPointerExitHandler {
  public RectTransform Desk;public HomeLayout.Region Region;
  RectTransform outline;
  bool hovering;

  public void OnPointerEnter(PointerEventData eventData) => hovering = true;
  public void OnPointerExit(PointerEventData eventData) => hovering = false;
  void OnDisable() {
   hovering = false;
   if (outline != null) outline.gameObject.SetActive(false);
  }
  void Update() {
   bool visible = hovering && GameShell.Instance != null && GameShell.Instance.Ready &&
       GameShell.Instance.ActivePage == "home";
   if (visible && outline == null) BuildOutline();
   if (outline != null && outline.gameObject.activeSelf != visible) outline.gameObject.SetActive(visible);
  }

  void BuildOutline() {
   const float scale = 1600f / 1840f;
   var center = ((RectTransform)transform).anchoredPosition;
   outline = GameArt.Rect("Desk hover outline", transform, Vector2.zero, Vector2.zero);
   for (int i = 0; i < Region.points.Length; i++) {
    Vector2 Local(Vector2 p) => new Vector2(p.x - 920, 517.5f - p.y) * scale - center;
    var start = Local(Region.points[i]);
    var end = Local(Region.points[(i + 1) % Region.points.Length]);
    var vector = end - start;
    var edge = GameArt.Rect("Paper edge", outline, (start + end) * .5f,
        new Vector2(vector.magnitude + 1.5f, 2.5f));
    edge.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg);
    var mark = edge.gameObject.AddComponent<Image>();
    mark.color = new Color(1f, .92f, .79f, .76f);
    mark.raycastTarget = false;
   }
  }

  public bool IsRaycastLocationValid(Vector2 screen,Camera camera){
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(Desk,screen,camera,out var p))return false;
   return Region.Contains(new Vector2(p.x*1840/1600+920,517.5f-p.y*1840/1600));
  }
 }
}
