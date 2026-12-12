using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Wanxi.Game {
 // Ignore empty corners of the bounding rectangle, so nearby photos remain unobstructed.
 public sealed class DeskHotspot:MonoBehaviour,ICanvasRaycastFilter, IPointerEnterHandler, IPointerExitHandler {
  public RectTransform Desk; internal HomeDesk Home;public HomeLayout.Region Region;
  RawImage lifted, shadow;
  Vector2 tilt, offset;
  float lift, baseAngle;
  Material watchTrim, paperEdge;
  Text watchTime;
  CanvasGroup watchFace;
  bool hovering;

  public void OnPointerEnter(PointerEventData eventData) => hovering = true;
  public void OnPointerExit(PointerEventData eventData) => hovering = false;
  void OnDisable() {
   hovering = false;
   if (lift > 0 && Home != null) Home.SetHover(Region.id, 0);
   lift = 0;
   tilt = Vector2.zero;
   if (lifted != null) lifted.gameObject.SetActive(false);
   if (shadow != null) shadow.gameObject.SetActive(false);
  }

  void Update() {
   bool home = GameShell.Instance != null && GameShell.Instance.Ready && GameShell.Instance.ActivePage == "home";
   float target = hovering && home ? 1f : 0f;
   bool still = GameSettings.Data.reduceMotion;
   float lastLift = lift;
   lift = !home || still ? target : Mathf.MoveTowards(lift, target, Time.unscaledDeltaTime * 8f);
   if (lift != lastLift && Home != null) Home.SetHover(Region.id, Mathf.SmoothStep(0, 1, lift));
   if (lift > 0 && lifted == null) BuildLift();
   if (lifted == null) return;
   if (lifted.gameObject.activeSelf != (lift > 0)) {
    lifted.gameObject.SetActive(lift > 0);
    shadow.gameObject.SetActive(lift > 0);
   }
   if (lift <= 0) return;
   var hit = (RectTransform)transform;
   var camera = GetComponentInParent<Canvas>().worldCamera;
   Vector2 cursor = Vector2.zero;
   if (target > 0 && !still && RectTransformUtility.ScreenPointToLocalPointInRectangle(hit, Input.mousePosition, camera, out var local))
    cursor = Vector2.ClampMagnitude(local / (hit.rect.size * .5f), 1);
   tilt = Vector2.Lerp(tilt, cursor, 1 - Mathf.Exp(-15 * Time.unscaledDeltaTime));
   float eased = Mathf.SmoothStep(0, 1, lift);
   float moving = still ? 0 : eased;
   lifted.rectTransform.localRotation = Quaternion.Euler(-tilt.y * 10f, tilt.x * 10f, baseAngle - tilt.x * 1.6f);
   lifted.rectTransform.localScale = Vector3.one * (1 + .035f * moving);
   lifted.rectTransform.anchoredPosition = offset + new Vector2(tilt.x * 4f, 6 * moving);
   lifted.color = new Color(1, 1, 1, eased);
   shadow.rectTransform.localRotation = lifted.rectTransform.localRotation;
   shadow.rectTransform.anchoredPosition = offset + new Vector2(3 + tilt.x * 3f, -5 * moving);
   shadow.color = new Color(.22f, .14f, .21f, .24f * eased);
   if (watchTime != null) {
    watchFace.alpha = eased;
    watchTime.text = System.DateTime.Now.ToString("HH:mm");
   }
  }

  void BuildLift() {
   var hit = (RectTransform)transform;
   var size = hit.sizeDelta;
   string source;
   var uv = new Rect(0, 0, 1, 1);
   switch (Region.id) {
    case "lin-photo": source = "HomePhotos/black-photo"; size = new Vector2(221, 278); break;
    case "xia-photo": source = "HomePhotos/red-photo"; size = new Vector2(214, 267); break;
    case "lily-paper":
     source = "HomeObjects/lily-paper";
     size = LilyPaperSurface.HomeSize;
     offset = LilyPaperSurface.HomeCenter - hit.anchoredPosition;
     break;
    case "notebook":
     source = "HomeObjects/sketchbook";
     size = new Vector2(502, 428);
     offset = new Vector2(-29, 62);
     break;
    case "watch":
     source = "HomeObjects/watch-transparent";
     size = new Vector2(106, 526);
     uv = new Rect(0, 0, 204f/340, 1);
     offset = new Vector2(-16, -53);
     baseAngle = -20;
     break;
    default: return;
   }
   var art = Resources.Load<Texture2D>(source);
   if (art == null) return;
   shadow = Layer("Object shadow");
   lifted = Layer("Lifted original artwork");
   if (Region.id == "lin-photo" || Region.id == "xia-photo" || Region.id == "lily-paper") {
    paperEdge = new Material(Resources.Load<Shader>("HomeLayout/PaperEdge"));
    lifted.material = paperEdge;
   }
   if (Region.id == "watch") {
    watchTrim = new Material(Resources.Load<Shader>("HomeLayout/DeskHover"));
    shadow.material = lifted.material = watchTrim;
    var face = GameArt.Rect("Live time on the lifted watch", lifted.transform, new Vector2(-5, 53), new Vector2(60, 22));
    watchFace = face.gameObject.AddComponent<CanvasGroup>();
    watchFace.blocksRaycasts = false;
    var patch = face.gameObject.AddComponent<Image>();
    patch.color = GameArt.Hex("604459");
    patch.raycastTarget = false;
    watchTime = GameArt.Text("Time", face, "", Vector2.zero, face.sizeDelta, 19, GameArt.Hex("F9E0D8"));
    watchTime.fontStyle = FontStyle.Bold;
    watchTime.raycastTarget = false;
   }

   RawImage Layer(string name) {
    var layer = GameArt.Rect(name, hit, offset, size).gameObject.AddComponent<RawImage>();
    layer.texture = art;
    layer.uvRect = uv;
    layer.raycastTarget = false;
    return layer;
   }
  }

  void OnDestroy() { if (watchTrim != null) Destroy(watchTrim); if (paperEdge != null) Destroy(paperEdge); }

  public bool IsRaycastLocationValid(Vector2 screen,Camera camera){
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(Desk,screen,camera,out var p))return false;
   return Region.Contains(new Vector2(p.x*1840/1600+920,517.5f-p.y*1840/1600));
  }
 }
}
