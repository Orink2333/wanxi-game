using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wanxi.Game {
    // One message as the team tunes it. JSON override: Resources/GameConfig/ChatRhythm.json
    // { "beats": [ { "sender": "xia", "wait": 0.6, "length": 0.5, "tempo": 0.2, "mark": "" }, ... ] }
    [Serializable]
    public sealed class ChatBeat {
        public string sender = "lin";   // "lin" = 小林 (green frame, right), "xia" = 小夏 (red frame, left)
        public float wait = .6f;        // seconds of "typing" before the bubble lands
        public float length = .5f;      // 0..1, bubble width (and line count) — no words, only shape
        public float tempo = .2f;       // 0..1, how agitated the landing is (faster pop, tremble)
        public string mark = "";        // optional single glyph instead of scribble lines, e.g. "？"
        public ChatBeat() { }
        public ChatBeat(string sender, float wait, float length, float tempo, string mark = "") {
            this.sender = sender; this.wait = wait; this.length = length; this.tempo = tempo; this.mark = mark;
        }
    }

    [Serializable]
    public sealed class ChatScript {
        public ChatBeat[] beats;
        public float longWait = 2f;       // waits at or above this draw a quiet gap divider
        public float endHold = 1.1f;      // pause after the last "？" before Finished fires

        // Placeholder rhythm, to be confirmed by the team (see 交接: 长等待之后由谁先回复).
        public static ChatScript Default() => new ChatScript {
            beats = new[] {
                // Easy, long, unhurried.
                new ChatBeat("xia", .55f, .78f, .05f),
                new ChatBeat("lin", .70f, .62f, .05f),
                new ChatBeat("xia", .60f, .86f, .08f),
                // The long wait. Who answers first after it is still a team decision.
                new ChatBeat("lin", 2.6f, .34f, .15f),
                new ChatBeat("xia", .90f, .28f, .25f),
                // Shorter, faster, sharper.
                new ChatBeat("lin", .42f, .22f, .45f),
                new ChatBeat("xia", .32f, .30f, .55f),
                new ChatBeat("lin", .24f, .16f, .70f),
                new ChatBeat("xia", .18f, .12f, .85f),
                // Ends on question marks, then the argument.
                new ChatBeat("lin", .14f, .08f, .95f, "？"),
                new ChatBeat("xia", .12f, .08f, 1f, "？"),
                new ChatBeat("lin", .10f, .08f, 1f, "？？")
            }
        };

        public static ChatScript Load() {
            var asset = Resources.Load<TextAsset>("GameConfig/ChatRhythm");
            if (asset != null) {
                try {
                    var parsed = JsonUtility.FromJson<ChatScript>(asset.text);
                    if (parsed != null && parsed.beats != null && parsed.beats.Length > 0) return parsed;
                } catch (Exception e) { Debug.LogWarning("ChatRhythm.json ignored: " + e.Message); }
            }
            return Default();
        }
    }

    // Wordless chat: each valid click sends exactly one message. Clicks during the typing wait
    // or the landing are ignored, so mashing never skips or doubles a message.
    public sealed class WordlessChat : MonoBehaviour {
        public int Sent { get; private set; }
        public bool Busy { get; private set; }
        public bool Completed { get; private set; }
        public int IgnoredClicks { get; private set; }
        public int Total => script != null && script.beats != null ? script.beats.Length : 0;
        public float Speed { get; set; } = 1;   // QA can play the rhythm faster
        public event Action Finished;

        static readonly Color Paper = GameArt.Hex("FFFDF8");
        static readonly Color Ink = GameArt.Hex("574844");
        static readonly Color XiaFrame = GameArt.Hex("C8584E");   // red frame
        static readonly Color LinFrame = GameArt.Hex("5E9A63");   // green frame

        const float BubbleHeight = 52, LineGap = 24, Gap = 16, MinWidth = 86, MaxWidth = 430;

        ChatScript script;
        RectTransform window, column;
        RectTransform typing;
        Image typingFrame;
        Text hint;
        float columnTarget, columnY;
        readonly List<RectTransform> bubbles = new List<RectTransform>();
        float stackHeight;
        bool finishedRaised;
        ChapterPopSound pop;

        public void Build(RectTransform parent, Vector2 size, ChatScript rhythm = null) {
            script = rhythm ?? ChatScript.Load();
            window = GameArt.Rect("Wordless chat window", parent, Vector2.zero, size);
            var bg = window.gameObject.AddComponent<Image>();
            bg.color = new Color(1, .99f, .96f, .92f);
            var click = window.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.onClick.AddListener(() => TrySend());
            window.gameObject.AddComponent<RectMask2D>();
            column = GameArt.Rect("Chat column", window, Vector2.zero, new Vector2(size.x - 60, 10));
            column.anchorMin = column.anchorMax = column.pivot = new Vector2(.5f, 1);
            column.anchoredPosition = new Vector2(0, -30);

            typing = GameArt.Rect("Typing dots", window, Vector2.zero, new Vector2(84, 40));
            typing.anchorMin = typing.anchorMax = new Vector2(.5f, 0);
            typingFrame = Paint("Typing frame", typing, Vector2.zero, typing.sizeDelta, LinFrame);
            Paint("Typing paper", typing, Vector2.zero, typing.sizeDelta - Vector2.one * 5, Paper);
            for (int i = 0; i < 3; i++) Paint("Dot " + i, typing, new Vector2((i - 1) * 18, 0), new Vector2(8, 8), Ink).rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            typing.gameObject.SetActive(false);

            hint = GameArt.Text("Chat send hint", window, "点击发送", new Vector2(0, -size.y * .5f + 26), new Vector2(300, 32), 18, GameArt.Plum);
            hint.font = GameArt.ChineseHand;
            pop = gameObject.AddComponent<ChapterPopSound>();
            pop.Initialize();
        }

        // Returns true only when this click started a send.
        public bool TrySend() {
            if (Completed || Busy || ChapterPause.IsPaused || Sent >= script.beats.Length) { IgnoredClicks++; return false; }
            StartCoroutine(Send(script.beats[Sent]));
            return true;
        }

        // Rebuild a finished chat instantly (re-entering the page, or reduce-motion jumps).
        public void ShowCompleted() {
            StopAllCoroutines();
            while (Sent < script.beats.Length) Land(script.beats[Sent], true);
            typing.gameObject.SetActive(false);
            Busy = false;
            Completed = true;
            finishedRaised = true;
            hint.text = "";
            columnY = columnTarget;
        }

        IEnumerator Send(ChatBeat beat) {
            Busy = true;
            hint.text = "";
            bool lin = beat.sender == "lin";
            bool reduced = GameSettings.Data.reduceMotion;
            if (beat.wait >= script.longWait) Divider();
            // Typing indicator on the sender's side for the beat's wait.
            typing.gameObject.SetActive(true);
            typingFrame.color = lin ? LinFrame : XiaFrame;
            float side = (window.sizeDelta.x * .5f - 30 - typing.sizeDelta.x * .5f) * (lin ? 1 : -1);
            typing.anchoredPosition = new Vector2(side, 40);
            float waited = 0, wait = beat.wait / Mathf.Max(.1f, Speed);
            while (waited < wait) {
                waited += ChapterPause.Delta;
                if (!reduced) {
                    float rate = Mathf.Lerp(5f, 14f, beat.tempo);
                    for (int i = 0; i < 3; i++) {
                        var dot = typing.GetChild(2 + i) as RectTransform;
                        dot.anchoredPosition = new Vector2((i - 1) * 18, Mathf.Max(0, Mathf.Sin(waited * rate - i * .9f)) * 5);
                    }
                }
                yield return null;
            }
            typing.gameObject.SetActive(false);
            var bubble = Land(beat, reduced);
            pop.Pop(Mathf.Lerp(.22f, .5f, beat.tempo));
            if (!reduced) yield return Pop(bubble, beat);
            Busy = false;
            if (Sent >= script.beats.Length) {
                Completed = true;
                yield return ChapterPause.Wait(script.endHold / Mathf.Max(.1f, Speed));
                RaiseFinished();
            }
        }

        RectTransform Land(ChatBeat beat, bool instant) {
            bool lin = beat.sender == "lin";
            float width = Mathf.Lerp(MinWidth, MaxWidth, Mathf.Clamp01(beat.length));
            int lines = string.IsNullOrEmpty(beat.mark) && beat.length > .72f ? 2 : 1;
            float height = BubbleHeight + (lines - 1) * LineGap;
            var size = new Vector2(width, height);
            // Hung from the column top; pivot on the sender's bottom corner so the pop grows out of the tail.
            var bubble = GameArt.Rect((lin ? "Lin" : "Xia") + " bubble " + Sent, column, Vector2.zero, size);
            bubble.anchorMin = bubble.anchorMax = new Vector2(.5f, 1);
            bubble.pivot = new Vector2(lin ? 1 : 0, 0);
            bubble.anchoredPosition = new Vector2((lin ? 1 : -1) * column.sizeDelta.x * .5f, -(stackHeight + height));
            Paint("Shadow", bubble, new Vector2(3, -4), size, new Color(.28f, .19f, .16f, .12f));
            Paint("Frame", bubble, Vector2.zero, size, lin ? LinFrame : XiaFrame);
            Paint("Paper", bubble, Vector2.zero, size - Vector2.one * 5, Paper);
            if (!string.IsNullOrEmpty(beat.mark)) {
                var text = GameArt.Text("Mark", bubble, beat.mark, Vector2.zero, size, 30, Ink);
                text.font = GameArt.ChineseHand;
            } else {
                // Wordless: scribble bars stand in for text; their length is the message length.
                float inner = width - 34;
                for (int l = 0; l < lines; l++) {
                    float w = inner * (l == lines - 1 && lines > 1 ? .58f : 1);
                    float y = ((lines - 1) * .5f - l) * LineGap;
                    Paint("Wordless line", bubble, new Vector2(-inner * .5f + w * .5f, y), new Vector2(w, 7), new Color(Ink.r, Ink.g, Ink.b, .28f));
                }
            }
            bubbles.Add(bubble);
            stackHeight += height + Gap;
            Sent++;
            // Newest message stays just above the typing row; older ones scroll up and out of the window.
            float visible = window.sizeDelta.y - 140;
            columnTarget = Mathf.Max(0, stackHeight - visible);
            if (instant) columnY = columnTarget;
            return bubble;
        }

        IEnumerator Pop(RectTransform bubble, ChatBeat beat) {
            float duration = Mathf.Lerp(.34f, .14f, beat.tempo) / Mathf.Max(.1f, Speed);
            float shake = beat.tempo > .75f ? Mathf.Lerp(0, 4, (beat.tempo - .75f) / .25f) : 0;
            var home = bubble.anchoredPosition;
            float age = 0;
            while (age < duration) {
                age = Mathf.Min(duration, age + ChapterPause.Delta);
                float t = age / duration;
                float back = 1 + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); // ease-out-back
                bubble.localScale = new Vector3(Mathf.LerpUnclamped(.25f, 1, back), Mathf.LerpUnclamped(.55f, 1, back), 1);
                bubble.anchoredPosition = home + (shake > 0 ? new Vector2(Mathf.Sin(age * 90) * shake * (1 - t), 0) : Vector2.zero);
                yield return null;
            }
            bubble.localScale = Vector3.one;
            bubble.anchoredPosition = home;
        }

        void Divider() {
            var line = Paint("Long wait gap", column, Vector2.zero, new Vector2(column.sizeDelta.x * .55f, 2), new Color(Ink.r, Ink.g, Ink.b, .18f));
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(.5f, 1);
            line.rectTransform.anchoredPosition = new Vector2(0, -(stackHeight + 6));
            stackHeight += 22;
        }

        void RaiseFinished() {
            if (finishedRaised) return;
            finishedRaised = true;
            Finished?.Invoke();
        }

        void Update() {
            if (column == null) return;
            float k = GameSettings.Data.reduceMotion ? 1 : 1 - Mathf.Exp(-ChapterPause.Delta * 12);
            columnY = Mathf.Lerp(columnY, columnTarget, k);
            column.anchoredPosition = new Vector2(0, -30 + columnY);
            if (hint != null && Sent == 0 && !Busy) {
                var c = hint.color;
                c.a = .45f + .35f * Mathf.Sin(Time.unscaledTime * 2.6f);
                hint.color = c;
            }
        }

        static Image Paint(string name, Transform parent, Vector2 position, Vector2 size, Color color) {
            var image = GameArt.Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
