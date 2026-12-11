using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wanxi.Game {
    // One Esc press closes exactly one layer.
    // Layers (opening skip, desk focus, chapter popups, in-game settings) register with a priority;
    // the highest open layer gets the press. Only when nothing is open does the scene fallback run
    // (home: notebook Back, chapters: open in-game settings). A layer that is still animating eats
    // the press, so a half-closed focus never lets the same key fall through to the settings book.
    [DefaultExecutionOrder(-1000)]
    public sealed class EscapeRouter : MonoBehaviour {
        public sealed class Layer {
            internal UnityEngine.Object Owner;
            internal int Priority;
            internal Func<bool> IsOpen;
            internal Action Close;
            internal int Order;
        }

        // Shared priorities, so new layers slot in without reading every caller.
        public const int OpeningPriority = 400;
        public const int FocusPriority = 300;      // photo / watch / lily focus on the home desk
        public const int PopupPriority = 200;      // chapter-local popups (notes, flashbacks)
        public const int SettingsPriority = 100;   // in-game settings overlay

        static EscapeRouter instance;
        static readonly List<Layer> layers = new List<Layer>();
        static UnityEngine.Object fallbackOwner;
        static Action fallback;
        static int consumedFrame = -1;
        static int order;

        public static bool ConsumedThisFrame => consumedFrame == Time.frameCount;
        public static string LastHandled { get; private set; } = "";

        static void Ensure() {
            if (instance != null) return;
            var go = new GameObject("Esc layer router");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideInHierarchy;
            instance = go.AddComponent<EscapeRouter>();
        }

        public static Layer Register(UnityEngine.Object owner, int priority, Func<bool> isOpen, Action close) {
            Ensure();
            var layer = new Layer { Owner = owner, Priority = priority, IsOpen = isOpen, Close = close, Order = ++order };
            layers.Add(layer);
            return layer;
        }

        public static void Unregister(Layer layer) { if (layer != null) layers.Remove(layer); }

        public static void SetFallback(UnityEngine.Object owner, Action action) {
            Ensure();
            fallbackOwner = owner;
            fallback = action;
        }

        public static void ClearFallback(UnityEngine.Object owner) {
            if (fallbackOwner == owner) { fallbackOwner = null; fallback = null; }
        }

        // Callable from tests or on-screen buttons that mean "Esc".
        public static bool Dispatch() {
            if (ConsumedThisFrame) return true;
            layers.RemoveAll(l => l.Owner == null);
            Layer best = null;
            foreach (var layer in layers) {
                bool open;
                try { open = layer.IsOpen(); } catch (Exception e) { Debug.LogException(e); open = false; }
                if (!open) continue;
                if (best == null || layer.Priority > best.Priority || (layer.Priority == best.Priority && layer.Order > best.Order))
                    best = layer;
            }
            if (best != null) {
                consumedFrame = Time.frameCount;
                LastHandled = best.Owner != null ? best.Owner.GetType().Name : "layer";
                best.Close?.Invoke();
                return true;
            }
            if (fallback != null && fallbackOwner != null) {
                consumedFrame = Time.frameCount;
                LastHandled = "fallback:" + fallbackOwner.GetType().Name;
                fallback();
                return true;
            }
            return false;
        }

        void Update() {
            if (Input.GetKeyDown(KeyCode.Escape)) Dispatch();
        }
    }
}
