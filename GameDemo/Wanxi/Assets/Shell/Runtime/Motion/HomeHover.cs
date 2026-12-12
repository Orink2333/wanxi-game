using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Hover feedback for the clickable objects on the home desk.
    // The hovered object is cut from the team's painting (DeskObjectOwners), lifts a few pixels,
    // grows ~3 %, gets a soft paper glow and an optional handwritten label. It only reacts while
    // the home page is idle, so it never fights the click focus (photo / watch / lily) or the
    // settings notebook flight. Reduce-motion keeps the glow and drops the lift.
    public sealed class HomeHover : MonoBehaviour {
        public static HomeHover Instance { get; private set; }

        // Region index (HomeLayout.Regions) -> label. Labels are placeholders for the team's
        // 主页悬停参考页; set ShowLabels = false to keep only the glow.
        public static readonly Dictionary<int, string> Labels = new Dictionary<int, string> {
            {0, "设置"}, {1, "林晚"}, {8, "夏熙"}, {9, "此刻"}, {7, "百合"}
        };
        public static bool ShowLabels = false;

        public int Hovered { get; private set; } = -1;
        public float Amount(int region) => region >= 0 && region < amounts.Length ? amounts[region] : 0;

        // Tuning.
        const float InSeconds = .16f, OutSeconds = .24f;
        static readonly Vector2 LiftUv = new Vector2(0, .0045f);
        const float Grow = .028f;

        HomeDesk desk;
        RawImage layer;
        Material material;
        readonly float[] amounts = new float[HomeLayout.Regions.Length];
        readonly Vector2[] centres = new Vector2[HomeLayout.Regions.Length];
        readonly Dictionary<int, CanvasGroup> labelGroups = new Dictionary<int, CanvasGroup>();
        readonly Dictionary<int, Vector2> labelHomes = new Dictionary<int, Vector2>();
        readonly List<Func<bool>> blockers = new List<Func<bool>>();
        RectTransform clock;
        Vector2 clockHome;
        Vector3 clockScale;
        bool clockDriven;
        bool glowOnly;

        public void Build(HomeDesk owner, bool glowOnly = false) {
            // The English desk lifts the source art, shadow and clock in DeskHotspot.
            this.glowOnly = glowOnly;
            Instance = this;
            desk = owner;
            var background = desk.Background.rectTransform;
            layer = GameArt.Rect("Desk hover lift", background.parent, background.anchoredPosition, background.sizeDelta).gameObject.AddComponent<RawImage>();
            layer.transform.SetSiblingIndex(background.GetSiblingIndex() + 1);
            layer.texture = desk.Background.texture;
            layer.raycastTarget = false;
            var shader = Shader.Find("Wanxi/DeskHover");
            if (shader == null) { Debug.LogWarning("Wanxi/DeskHover shader missing; home hover disabled."); layer.enabled = false; return; }
            material = new Material(shader);
            material.SetFloat("_GlowOnly", glowOnly ? 1 : 0);
            material.SetTexture("_Owners", Resources.Load<Texture2D>("GameConfig/DeskObjectOwners"));
            material.SetVector("_Lift", LiftUv);
            material.SetFloat("_Grow", Grow);
            layer.material = material;
            for (int i = 0; i < centres.Length; i++) centres[i] = Centre(HomeLayout.Regions[i]);
            clock = desk.ClockGroup.transform as RectTransform;
            clockHome = clock.anchoredPosition;
            clockScale = clock.localScale;
            // Default blockers: anything that is not the idle home page.
            blockers.Add(() => GameShell.Instance == null || !GameShell.Instance.Ready || GameShell.Instance.ActivePage != "home");
            blockers.Add(() => OpeningSequence.Instance != null && !OpeningSequence.Instance.Finished);
            Push();
        }

        // Attach hover to a clickable hotspot. Codex: call this for the lily hotspot too, e.g.
        // HomeHover.Instance.Track(lilyButton.gameObject, 7);
        public void Track(GameObject hotspot, int region) {
            var target = hotspot.GetComponent<HomeHoverTarget>();
            if (target == null) target = hotspot.AddComponent<HomeHoverTarget>();
            target.Region = region;
            target.Owner = this;
            if (ShowLabels && Labels.TryGetValue(region, out var text) && !labelGroups.ContainsKey(region)) BuildLabel(region, text);
        }

        // Extra conditions that silence hover (e.g. the lily focus while it is open).
        public void AddBlocker(Func<bool> blocked) { if (blocked != null) blockers.Add(blocked); }

        internal void Enter(int region) { Hovered = region; }
        internal void Exit(int region) { if (Hovered == region) Hovered = -1; }

        bool Blocked() {
            foreach (var b in blockers) {
                try { if (b()) return true; } catch (Exception) { return true; }
            }
            return false;
        }

        void Update() {
            if (material == null) return;
            int target = Blocked() ? -1 : Hovered;
            float dt = Time.unscaledDeltaTime;
            bool reduced = GameSettings.Data.reduceMotion;
            for (int i = 0; i < amounts.Length; i++) {
                float goal = i == target ? 1 : 0;
                float seconds = reduced ? .05f : goal > amounts[i] ? InSeconds : OutSeconds;
                amounts[i] = Mathf.MoveTowards(amounts[i], goal, dt / seconds);
            }
            Push();
        }

        void Push() {
            // The two strongest objects go to the shader (the one arriving and the one leaving).
            int a = -1, b = -1;
            for (int i = 0; i < amounts.Length; i++) {
                if (amounts[i] <= 0) continue;
                if (a < 0 || amounts[i] > amounts[a]) { b = a; a = i; }
                else if (b < 0 || amounts[i] > amounts[b]) b = i;
            }
            bool reduced = GameSettings.Data.reduceMotion;
            material.SetFloat("_Motion", reduced ? 0 : 1);
            Slot("A", a);
            Slot("B", b);
            layer.enabled = a >= 0;
            if (!glowOnly) FollowClock(reduced);
            foreach (var pair in labelGroups) {
                float e = Ease(amounts[pair.Key]);
                pair.Value.alpha = e;
                ((RectTransform)pair.Value.transform).anchoredPosition = labelHomes[pair.Key] + Vector2.up * (reduced ? 0 : 8 * e);
            }
        }

        void Slot(string slot, int region) {
            material.SetFloat("_Id" + slot, region < 0 ? 0 : region + 1);
            material.SetFloat("_Amount" + slot, region < 0 ? 0 : Ease(amounts[region]));
            if (region >= 0) material.SetVector("_Center" + slot, centres[region]);
        }

        // The live clock digits sit above the painting; move them with the lifted watch.
        // Only while the watch is (or was just) hovered: the focus overlays move the clock too.
        void FollowClock(bool reduced) {
            const int watch = 9;
            if (amounts[watch] <= 0) {
                if (clockDriven) { clock.anchoredPosition = clockHome; clock.localScale = clockScale; clockDriven = false; }
                return;
            }
            clockDriven = true;
            float m = reduced ? 0 : Ease(amounts[watch]);
            float scale = 1 + Grow * m;
            var uv = new Vector2(clockHome.x / 1600 + .5f, clockHome.y / 900 + .5f);
            var moved = centres[watch] + (uv - centres[watch]) * scale + LiftUv * m;
            clock.anchoredPosition = new Vector2((moved.x - .5f) * 1600, (moved.y - .5f) * 900);
            clock.localScale = clockScale * scale;
        }

        void BuildLabel(int region, string text) {
            var r = HomeLayout.Regions[region];
            Vector2 lo = r.points[0], hi = lo;
            foreach (var p in r.points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            const float k = 1600f / 1840f;
            // Above the object's top edge, clamped inside the frame.
            var anchor = new Vector2(((lo.x + hi.x) * .5f - 920) * k, (517.5f - lo.y) * k + 22);
            if (anchor.y > 405) anchor.y = (517.5f - hi.y) * k - 22; // objects touching the top edge: label underneath
            anchor.x = Mathf.Clamp(anchor.x, -740, 740);
            var rt = GameArt.Rect("Hover label " + HomeLayout.Regions[region].id, layer.transform.parent, anchor, new Vector2(160, 34));
            rt.SetSiblingIndex(layer.transform.GetSiblingIndex() + 1);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            var label = GameArt.Text("label", rt, text, Vector2.zero, rt.sizeDelta, 21, GameArt.Hex("6A4960"));
            label.font = GameArt.ChineseHand;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1, .96f, .92f, .85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            labelGroups[region] = group;
            labelHomes[region] = anchor;
        }

        static Vector2 Centre(HomeLayout.Region r) {
            Vector2 lo = r.points[0], hi = lo;
            foreach (var p in r.points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            var c = (lo + hi) * .5f;
            return new Vector2(c.x / 1840, 1 - c.y / 1035);
        }

        static float Ease(float t) => t * t * (3 - 2 * t);

        void OnDestroy() {
            if (Instance == this) Instance = null;
            if (material != null) Destroy(material);
        }
    }

    // Lives on a hotspot button; DeskHotspot's polygon filter already limits it to the painted object.
    public sealed class HomeHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
        public int Region;
        internal HomeHover Owner;
        public void OnPointerEnter(PointerEventData e) { if (Owner != null) Owner.Enter(Region); }
        public void OnPointerExit(PointerEventData e) { if (Owner != null) Owner.Exit(Region); }
        void OnDisable() { if (Owner != null) Owner.Exit(Region); }
    }
}
