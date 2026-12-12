using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal sealed class ArgumentTiming : MonoBehaviour {
        const float ClosingTime = 13f;
        const float TrackWidth = 400f;
        const float Center = .57f;
        readonly Queue<float> responses = new Queue<float>();
        readonly Queue<RectTransform> lin = new Queue<RectTransform>();
        readonly Queue<RectTransform> xia = new Queue<RectTransform>();
        RectTransform art, window, cursor;
        Graphic windowInk;
        Material round;
        ChapterPopSound sound;
        Func<bool> paused;
        Action<string> setHint;
        Action complete;
        float age, travel, marker, halfWidth = .11f, lastPress = -1, lastResponse, shake;
        int lines, replies;
        bool windowClosed;
        internal bool Finished { get; private set; }
        internal bool IsOverheated => windowClosed;
        internal bool IsInWindow => !windowClosed && Mathf.Abs(marker - Center) <= halfWidth;

        internal void Build(RectTransform parent, Func<bool> isPaused, Action<string> hint, Action onComplete, ChapterPopSound pop) {
            art = parent;
            paused = isPaused;
            setHint = hint;
            complete = onComplete;
            sound = pop;
            round = new Material(Resources.Load<Shader>("ComicPreview/ConversationPaper"));
            var track = GameArt.Rect("Conversation timing track", art, new Vector2(0, -art.rect.height * .5f + 30), new Vector2(432, 36));
            Paper("Track edge", track, Vector2.zero, track.sizeDelta, "907061");
            Paper("Track paper", track, Vector2.zero, new Vector2(428, 32), "F8E9D8");
            Paper("Track line", track, Vector2.zero, new Vector2(TrackWidth, 3), "C6A895");
            windowInk = Paper("Careful reply window", track, new Vector2(TrackWidth * (Center - .5f), 0),
                new Vector2(TrackWidth * halfWidth * 2, 21), "855E4E");
            window = windowInk.rectTransform;
            cursor = Paper("Moving marker", track, new Vector2(-TrackWidth * .5f, 0), new Vector2(7, 26), "D5A05B").rectTransform;
            setHint("Click anywhere when the marker is in the dark zone.");
        }

        internal void Press() {
            if (Finished || paused()) return;
            bool careful = IsInWindow;
            string[] soft = { "……", "I just meant…", "Wait. Hear me out." };
            string[] sharp = { "You never listen.", "Every single time.", "Forget it, then." };
            Bubble(lin, true, careful ? soft[lines % soft.Length] : sharp[lines % sharp.Length], !careful);
            lines++;
            sound.Pop(careful ? .36f : .61f);
            if (!careful) shake = .22f;

            float interval = lastPress < 0 ? .65f : Mathf.Clamp(age - lastPress, .10f, 1.3f);
            lastPress = age;
            lastResponse = Mathf.Max(age + Mathf.Lerp(.14f, .66f, Mathf.InverseLerp(.10f, 1.3f, interval)), lastResponse + .095f);
            responses.Enqueue(lastResponse);

        }

        // Judge against the cursor in the frame the player saw before this input.
        void LateUpdate() {
            if (art == null || paused()) return;
            float dt = Time.unscaledDeltaTime;
            age += dt;
            float pressure = Mathf.Clamp01(age / ClosingTime);
            travel += dt * Mathf.Lerp(.82f, 25f, Mathf.Pow(pressure, 3.4f));
            marker = Mathf.PingPong(travel, 1);
            halfWidth = Mathf.Lerp(.11f, .003f, Mathf.Pow(pressure, 1.65f));
            cursor.anchoredPosition = new Vector2(TrackWidth * (marker - .5f), 0);
            window.sizeDelta = new Vector2(Mathf.Max(2, TrackWidth * halfWidth * 2), 21);
            if (!windowClosed && age >= ClosingTime) {
                windowClosed = true;
                Finished = true;
                art.anchoredPosition = Vector2.zero;
                complete();
                return;
            }

            if (responses.Count > 0 && responses.Peek() <= age) {
                responses.Dequeue();
                string[] answers = { "……", "I'm listening.", "Let me finish." };
                Bubble(xia, false, answers[replies++ % 3], false);
                sound.Pop(.30f);
            }
            shake = Mathf.Max(0, shake - dt);
            art.anchoredPosition = shake > 0 && !GameSettings.Data.reduceMotion
                ? new Vector2(Mathf.Sin(shake * 170) * shake * 22, Mathf.Cos(shake * 123) * shake * 9) : Vector2.zero;

        }

        void Bubble(Queue<RectTransform> stack, bool left, string message, bool harsh) {
            float x = left ? -128 : 128;
            if (stack.Count == 3) Destroy(stack.Dequeue().gameObject);
            var bubble = GameArt.Rect(left ? "Lin's message" : "Xia's reply", art, Vector2.zero, new Vector2(185, 49));
            // Solid speaker colours, as in the phone chat: Lin green on the left, Xia red on the right.
            // A sharp line from Lin darkens her green instead of changing who is speaking.
            var fill = left ? ChatAvatar.LinColour : ChatAvatar.XiaColour;
            if (harsh) fill = Color.Lerp(fill, GameArt.Hex("2A1C1A"), .32f);
            var outline = Color.Lerp(fill, Color.black, .25f);
            var tail = Paper("Paper fold", bubble, new Vector2(left ? -88 : 88, -6), new Vector2(13, 13), fill);
            tail.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            Paper("Paper edge", bubble, Vector2.zero, bubble.sizeDelta, outline);
            Paper("Bubble paper", bubble, Vector2.zero, bubble.sizeDelta - new Vector2(2, 2), fill);
            ChatAvatar.Create(bubble, left, new Vector2(left ? -122 : 122, 0), 42);
            var text = GameArt.Text("Message", bubble, message, Vector2.zero, bubble.sizeDelta, 17, GameArt.Hex("FFF8F0"));
            text.font = GameArt.ChineseHand;
            text.raycastTarget = false;
            stack.Enqueue(bubble);
            int slot = 0;
            foreach (var line in stack) line.anchoredPosition = new Vector2(x, 180 - 58 * slot++);
            if (!GameSettings.Data.reduceMotion) {
                bubble.localScale = Vector3.one * .84f;
                LeanTween.scale(bubble.gameObject, Vector3.one, .18f).setEaseOutBack().setIgnoreTimeScale(true);
            }
        }

        Image Paper(string name, RectTransform root, Vector2 at, Vector2 size, string tint) => Paper(name, root, at, size, GameArt.Hex(tint));

        Image Paper(string name, RectTransform root, Vector2 at, Vector2 size, Color tint) {
            var image = GameArt.Rect(name, root, at, size).gameObject.AddComponent<Image>();
            image.color = tint;
            image.material = round;
            image.raycastTarget = false;
            return image;
        }

        void OnDestroy() { if (round != null) Destroy(round); }
    }
}
