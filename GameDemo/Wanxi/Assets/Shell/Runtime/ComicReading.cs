using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    // Buttons and the draggable props handle their own events before the empty paper.
    internal sealed class ReadingSurface : MonoBehaviour, IPointerDownHandler, IPointerClickHandler {
        internal ComicPreview Chapter;
        bool timed;
        public void OnPointerDown(PointerEventData e) {
            timed = e.button == PointerEventData.InputButton.Left && Chapter.PressTiming();
        }
        public void OnPointerClick(PointerEventData e) {
            if (!timed && e.button == PointerEventData.InputButton.Left && !e.dragging) Chapter.TapPaper();
        }
    }

    // Discrete cuts use one impulse per gesture. Continuous shots still consume distance.
    internal sealed class ReadingWheel {
        float distance, last = -1, fired = -1;
        bool consumed;
        internal int Read(float delta) {
            if (Mathf.Abs(delta) < .001f) return 0;
            float now = Time.unscaledTime;
            if (now - last > .11f || distance * delta < 0) { consumed = false; distance = 0; }
            last = now;
            distance += delta;
            // A sustained mouse wheel can continue turning. Ignore a touchpad's decaying tail.
            if (consumed && (now-fired < .37f || Mathf.Abs(delta) < .75f)) return 0;
            if (Mathf.Abs(distance) < .14f) return 0;
            fired = now;
            consumed = true;
            return delta < 0 ? -1 : 1;
        }
    }

    public sealed partial class ComicPreview {
        readonly ReadingWheel readingWheel = new ReadingWheel();
        List<Panel> readingPanels;
        int revealed, sent;
        bool diaryFinished;
        RectTransform thread;
        float threadBottom;
        bool IsChat => !DemoChapterFlow.UseLegacyValidation && act.Id == "conflict" && index == 0;
        internal string CurrentArt => Pages[index].Art[0];
        internal int Sent => sent;
        internal bool PressTiming() {
            if (!IsArgumentTiming || paused || ending) return false;
            argument?.Press();
            return true;
        }
        internal void TapPaper() {
            if (!IsArgumentTiming && !IsFridge && !IsNoteIntro) Advance();
        }
        void ResetReading() {
            sequence = null;
            readingPanels = null;
            revealed = sent = 0;
            diaryFinished = false;
            thread = null;
            chapterInput.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }

        // Opening panel occupies the spread. On the next beat the gutter travels
        // across the artwork, reframing it around the subject as the new panel enters.
        void BuildReadingPanels(string[] art, int direction) {
            readingPanels = new List<Panel>();
            foreach (var id in art) {
                var panel = AddPanel(id, Vector2.zero, new Vector2(1180, 626));
                panel.Frame.Find("Ink frame").GetComponent<Image>().color = GameArt.Hex("795D55");
                panel.Opacity.alpha = 0;
                readingPanels.Add(panel);
            }
            Reveal(direction < 0 ? art.Length : 1, true);
        }

        void Reveal(int count, bool entering = false) {
            if (sequence != null) StopCoroutine(sequence);
            int before = entering ? count : revealed;
            revealed = count;
            if (!DailyFridge) previous.interactable = index > 0 || count > 1;
            pageChange = Time.unscaledTime + GameSettings.Duration(.27f);
            if (!entering) pageSound.Play(.32f);
            sequence = StartCoroutine(Reframe(before, count, entering));
        }

        Rect Composition(int slot, int count) {
            if (count == 1 && slot == 0) return new Rect(0, 0, 1160, 646);
            bool triple = readingPanels.Count == 3;
            if (triple) {
                if (slot == 0) return new Rect(-320, 0, 550, 618);
                if (slot == 1 && count < 3) return new Rect(284, 0, 624, 590);
                return new Rect(284, slot == 1 ? 157 : -157, 624, 298);
            }
            bool reverse = index % 2 != 0;
            float left = Pages[index].Comparison ? 586 : reverse ? 504 : 674;
            int lift = reverse ? -24 : 24;
            return slot == 0 ? new Rect(-596+left/2, lift, left, 582)
                : new Rect(12+left/2, -lift, 1168-left, 582);
        }

        static float Focus(string id) {
            switch (id) {
                case "01": return .30f;
                case "02": return .65f;
                case "07": return .41f;
                case "09": case "10": case "11": return .42f;
                case "04": case "28": case "29": case "31": return .46f;
                case "33A": case "33B": return .45f;
                default: return .5f;
            }
        }

        static void Crop(Panel panel, Vector2 size, float subject, float zoom) {
            panel.Frame.sizeDelta = size;
            for (int n=0;n<3;n++) ((RectTransform)panel.Frame.GetChild(n)).sizeDelta =
                n == 2 ? size - Vector2.one * 5 : size;
            Vector2 opening = size - Vector2.one * 13;
            panel.ImageArea.sizeDelta = panel.Art.rectTransform.sizeDelta = opening;
            Texture tex = panel.Art.texture;
            float ratio = opening.x * tex.height / (opening.y * tex.width);
            float w = Mathf.Min(1,ratio)/zoom, h = Mathf.Min(1,1/ratio)/zoom;
            panel.Art.uvRect = new Rect(Mathf.Clamp(subject-w*.5f,0,1-w), (1-h)*.74f, w, h);
        }

        IEnumerator Reframe(int before, int count, bool entering) {
            bool reduced = GameSettings.Data.reduceMotion;
            float duration = Mathf.Lerp(.42f,.29f,GameSettings.Data.textSpeed);
            for (float age=0;;age+=Time.unscaledDeltaTime) {
                while (paused) yield return null;
                float t = reduced ? 1 : Mathf.Clamp01(age/duration);
                float ease = 1-Mathf.Pow(1-t,3);
                if (outgoing != null) outgoing.GetComponent<CanvasGroup>().alpha = 1-ease;
                for(int i=0;i<readingPanels.Count;i++){
                    var p=readingPanels[i];
                    Rect from=Composition(i,before), to=Composition(i,count);
                    float alpha = i>=count ? (i<before ? 1-ease : 0) : entering || i>=before ? ease : 1;
                    p.Opacity.alpha = alpha;
                    if(alpha<=0)continue;
                    Vector2 slide = i==2 ? new Vector2(12,-86) : i==0 ? new Vector2(-38,0) : new Vector2(120,12);
                    p.Frame.anchoredPosition=Vector2.Lerp(from.position,to.position,ease)+slide*(1-alpha);
                    Crop(p, Vector2.Lerp(from.size,to.size,ease),Focus(Pages[index].Art[i]),1+.065f*(1-alpha));
                    p.Art.color = Color.Lerp(p.Art.color, i==count-1 ? Color.white : GameArt.Hex("F2EAE4"),ease);
                }
                if(t>=1)break;
                yield return null;
            }
            if(outgoing!=null){Destroy(outgoing.gameObject);outgoing=null;}
            sequence=null;
        }

        // Signed lengths encode speaker and cadence. Only the last bubble has text.
        static readonly int[] ChatWidths = { 208, 288, 156, -178, 242, 164, -125, 279, -94, 202, 146, 119, 86, 72 };
        void BuildChat() {
            var screen=GameArt.Rect("Phone close-up",strip,Vector2.zero,new Vector2(1130,614));
            Paint("Blush",screen,Vector2.zero,screen.sizeDelta,GameArt.Hex("F2DDCA"));
            screen.gameObject.AddComponent<RectMask2D>();
            var phone=GameArt.Rect("Phone",screen,Vector2.zero,new Vector2(664,1120));
            phone.localEulerAngles=Vector3.forward*17;
            Paint("Soft shadow",phone,new Vector2(-23,-8),phone.sizeDelta,GameArt.Hex("DBB8A9"));
            Paint("Case ink",phone,Vector2.zero,phone.sizeDelta,GameArt.Hex("775754"));
            Paint("Case",phone,Vector2.zero,new Vector2(658,1120),GameArt.Hex("FFFAF3"));
            Paint("Glass edge",phone,Vector2.zero,new Vector2(607,1120),GameArt.Hex("886862"));
            Paint("Glass",phone,Vector2.zero,new Vector2(602,1120),GameArt.Hex("FFFDFC"));
            thread=GameArt.Rect("Message history",phone,Vector2.zero,new Vector2(600,1100));
            threadBottom=178;
            Clock("16:32");
            actionResult.text="Click or scroll down to send a message.";
            nextLabel.text="Send";
            replay.gameObject.SetActive(true);
            if (outgoing != null) { Destroy(outgoing.gameObject); outgoing=null; }
            if(!GameSettings.Data.reduceMotion){
                stripOpacity.alpha=0;
                LeanTween.alphaCanvas(stripOpacity,1,.25f).setIgnoreTimeScale(true);
            }
        }
        void Clock(string time) {
            var text=HandText("Timestamp",thread,time,new Vector2(0,threadBottom),new Vector2(210,52),27);
            text.color=GameArt.Hex("987D79");
            text.raycastTarget=false;
            threadBottom-=72;
        }
        void SendMessageBeat() {
            if(sent==3) Clock("19:47");
            int value=ChatWidths[sent++];
            bool left=value>0;
            float width=Mathf.Abs(value);
            // Bubbles stop short of the screen edge to leave room for the sender's avatar.
            float x=(left?-1:1)*(213-width*.5f);
            var bubble=GameArt.Rect(left?"Xia · outgoing":"Lin · reply",thread,new Vector2(x,threadBottom),new Vector2(width,56));
            var ink=left?ChatAvatar.XiaColour:ChatAvatar.LinColour;
            var shape=bubble.gameObject.AddComponent<ChatOutline>();
            shape.color=Color.Lerp(ink,Color.black,.22f);
            shape.Fill=ink;
            shape.Left=left;
            shape.raycastTarget=false;
            ChatAvatar.Create(bubble,!left,new Vector2((left?-1:1)*(width*.5f+33),0),46,phone:true);
            if(sent==ChatWidths.Length){
                var mark=HandText("Question",bubble,"？",new Vector2(3,0),bubble.sizeDelta,36);
                mark.color=GameArt.Hex("FFF7EF");
                nextLabel.text="Next ↓";
                actionResult.text="";
            }
            float target=Mathf.Max(0,-threadBottom-129);
            threadBottom-=76;
            float duration=Mathf.Lerp(.32f,.085f,sent/(float)ChatWidths.Length);
            pop.Pop(left?.35f:.28f);
            LeanTween.cancel(thread.gameObject);
            if(GameSettings.Data.reduceMotion)thread.anchoredPosition=Vector2.up*target;
            else {
                LeanTween.moveY(thread,target,duration).setEaseOutCubic().setIgnoreTimeScale(true);
                bubble.localScale=Vector3.one*.65f;
                LeanTween.scale(bubble.gameObject,Vector3.one,duration).setEaseOutBack().setIgnoreTimeScale(true);
            }
            if(sent==ChatWidths.Length)pageChange=Time.unscaledTime+.4f;
        }

        IEnumerator NotifyPhone() {
            pop.Pop(.50f);
            if(GameSettings.Data.reduceMotion)yield break;
            var page=(RectTransform)chapterInput.transform;
            for(float age=0;age<.30f;age+=Time.unscaledDeltaTime){
                while(paused)yield return null;
                float power=1-age/.30f;
                page.anchoredPosition=new Vector2(5*Mathf.Sin(142*age),3*Mathf.Sin(91*age))*power;
                yield return null;
            }
            page.anchoredPosition=Vector2.zero;
        }
    }

    // Hand-sized rounded speech outlines and a continuous tail. The default UI
    // material respects the rectangular viewport even as old bubbles scroll off.
    internal sealed class ChatOutline : MaskableGraphic {
        internal bool Left;
        internal Color Fill = Color.white;   // solid speaker colour inside the ink outline
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            var rect=rectTransform.rect;
            for(int layer=0;layer<2;layer++){
                float pad=layer*3.4f;
                float w=rect.width/2-pad, h=rect.height/2-pad, r=12-pad;
                Color tint=layer==0?color:Fill;
                int first=mesh.currentVertCount;
                mesh.AddVert(Vector3.zero,tint,Vector2.zero);
                void Add(float x,float y){
                    int n=mesh.currentVertCount;
                    mesh.AddVert(new Vector3(Left?x:-x,y),tint,Vector2.zero);
                    if(n>first+1)mesh.AddTriangle(first,n-1,n);
                }
                for(int corner=0;corner<4;corner++){
                    if(corner==2){Add(-w,1-pad);Add(-w-16+2*pad,-13+pad);Add(-w,-12+pad);}
                    for(int j=0;j<=6;j++){
                        float angle=(corner+j/6f)*Mathf.PI*.5f;
                        Add((corner==1||corner==2?-1:1)*(w-r)+r*Mathf.Cos(angle),
                            (corner<2?1:-1)*(h-r)+r*Mathf.Sin(angle));
                    }
                }
                mesh.AddTriangle(first,mesh.currentVertCount-1,first+1);
            }
        }
    }
}
