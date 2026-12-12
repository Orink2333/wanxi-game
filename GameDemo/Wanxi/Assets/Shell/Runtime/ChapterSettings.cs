using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wanxi.Game {
    internal sealed class ChapterSettings : MonoBehaviour {
        CanvasGroup ink;
        GameObject previousSelection;

        internal static ChapterSettings Build(Transform parent, Action resume, Action restart,
            Action leave, Action audioChanged, IDictionary<string, Button> buttons = null) {
            var root = GameArt.Rect("Chapter settings", parent, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            var shade = root.gameObject.AddComponent<Image>();
            shade.color = new Color(.22f, .15f, .16f, .46f);
            var settings = root.gameObject.AddComponent<ChapterSettings>();

            var sheet = GameArt.Rect("Settings sheet", root, Vector2.zero, new Vector2(940, 650));
            sheet.gameObject.AddComponent<Image>().color = GameArt.Hex("F9F0E5");
            settings.ink = sheet.gameObject.AddComponent<CanvasGroup>();
            settings.Label(sheet, "Settings", new Vector2(0, 252), 38);
            settings.AddSlider(sheet, "Music", 149, GameSettings.Data.music, value => {
                GameSettings.Data.music = value;
                audioChanged?.Invoke();
            });
            settings.AddSlider(sheet, "Sound effects", 77, GameSettings.Data.effects, value => {
                GameSettings.Data.effects = value;
                audioChanged?.Invoke();
            });
            settings.AddSlider(sheet, "Page speed", 5, GameSettings.Data.textSpeed,
                value => GameSettings.Data.textSpeed = value);

            AddToggle("reduce-motion", "Reduce motion", new Vector2(-192, -89),
                () => GameSettings.Data.reduceMotion, value => GameSettings.Data.reduceMotion = value);
            AddToggle("fullscreen", "Full screen", new Vector2(192, -89),
                () => GameSettings.Data.fullscreen, value => {
                    GameSettings.Data.fullscreen = value;
                    if (!GameSettings.Testing) Screen.fullScreen = value;
                });

            AddButton("resume", "Resume", new Vector2(0, -181), resume);
            AddButton("restart", "Restart chapter", new Vector2(-220, -251), restart);
            AddButton("home", "Chapters", new Vector2(220, -251), leave);
            root.gameObject.SetActive(false);
            return settings;

            Button AddButton(string id, string label, Vector2 position, Action callback) {
                var button = GameArt.Button(id, sheet, label, position, new Vector2(305, 53), callback, true, 24);
                button.GetComponentInChildren<Text>().font = GameArt.ChineseHand;
                if (buttons != null) buttons[id] = button;
                return button;
            }

            void AddToggle(string id, string label, Vector2 position, Func<bool> get, Action<bool> set) {
                Text text = null;
                string Caption() => label + (get() ? " · On" : " · Off");
                var button = AddButton(id, Caption(), position, () => {
                    set(!get());
                    GameSettings.Save();
                    text.text = Caption();
                });
                text = button.GetComponentInChildren<Text>();
            }
        }

        void Label(Transform parent, string value, Vector2 position, int size) {
            var label = GameArt.Text(value, parent, value, position, new Vector2(230, 52), size);
            label.font = GameArt.ChineseHand;
            label.raycastTarget = false;
        }

        void AddSlider(Transform sheet, string name, float y, float initial, Action<float> change) {
            Label(sheet, name, new Vector2(-301, y), 24);
            var bar = GameArt.Rect(name, sheet, new Vector2(28, y), new Vector2(420, 50));
            bar.gameObject.AddComponent<Image>().color = Color.clear;
            var line = GameArt.Rect("Slider track", bar, Vector2.zero, new Vector2(420, 5));
            line.gameObject.AddComponent<Image>().color = GameArt.Hex("C9B4A7");
            var handleSpace = GameArt.Rect("Slider range", bar, Vector2.zero, new Vector2(396, 0));
            var handle = GameArt.Rect("Slider handle", handleSpace, Vector2.zero, new Vector2(24, 24));
            var image = handle.gameObject.AddComponent<Image>();
            image.color = GameArt.Hex("896269");
            var slider = bar.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = image;
            slider.value = initial;
            var amount = GameArt.Text("Value", sheet, "", new Vector2(315, y), new Vector2(90, 48), 21);
            amount.font = GameArt.ChineseHand;
            amount.text = Mathf.RoundToInt(initial * 100) + "%";
            slider.onValueChanged.AddListener(value => {
                amount.text = Mathf.RoundToInt(value * 100) + "%";
                change(value);
                GameSettings.Save();
            });
        }

        internal void Show(bool visible) {
            if (visible == gameObject.activeSelf) return;
            var events = EventSystem.current;
            if (visible) {
                previousSelection = events == null ? null : events.currentSelectedGameObject;
                if (events != null) events.SetSelectedGameObject(null);
                gameObject.SetActive(true);
                StartCoroutine(Reveal());
            } else {
                GameSettings.Save();
                gameObject.SetActive(false);
                if (events != null) events.SetSelectedGameObject(previousSelection);
                previousSelection = null;
            }
        }

        IEnumerator Reveal() {
            var duration = GameSettings.Duration(.22f);
            ink.alpha = 0;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime) {
                ink.alpha = Mathf.SmoothStep(0, 1, elapsed / duration);
                yield return null;
            }
            ink.alpha = 1;
        }
    }
}
