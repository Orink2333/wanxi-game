using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using Wanxi.ComicTemplate;

namespace Wanxi.Game {
    // Comic versions of chapter 4's three memories and of chapter 6, played from inside ComicPreview.
    // The goldfish, the dress and growing apart each have a hand-directed reel (ComicReel); the cake
    // and the reunion use the comic cutscene template. A ComicCutscene asset with the same name in
    // Resources/ComicCutscenes/ replaces either, so the art team can retune layouts and timing in
    // the Inspector without touching code.
    internal static class ChapterComics {
        internal const string DailyFish = "Daily-Fish";
        internal const string DailyCake = "Daily-Cake";
        internal const string DailyDress = "Daily-Dress";
        internal const string Growth = "Growth";
        internal const string Reunion = "Reunion";

        const string Art = "ComicPreview/";

        // True when this sequence plays as a hand-directed reel rather than template pages.
        internal static bool Reel(string name, out ComicReel.Kind kind) {
            kind = ComicReel.Kind.Fish;
            if (Resources.Load<ComicCutscene>(ComicCutscenePlayer.ResourceFolder + name) != null) return false;
            switch (name) {
                case DailyFish: kind = ComicReel.Kind.Fish; return true;
                case DailyDress: kind = ComicReel.Kind.Dress; return true;
                case Growth: kind = ComicReel.Kind.Growth; return true;
                default: return false;
            }
        }

        internal static ComicCutscene Load(string name) {
            var asset = Resources.Load<ComicCutscene>(ComicCutscenePlayer.ResourceFolder + name);
            if (asset != null) return asset;
            var c = ScriptableObject.CreateInstance<ComicCutscene>();
            c.name = name + " (built-in)";
            // Same paper as the chapter around it, so entering and leaving the comic is seamless;
            // pages scroll upward like the rest of the chapter.
            c.backdrop = GameArt.Hex("F8EFE3");
            c.paper = GameArt.Hex("FFFDF8");
            c.ink = GameArt.Hex("5A4741");
            c.turn = ComicTurn.Up;
            c.timing.border = 3;
            c.timing.dimTo = .45f;
            c.timing.dimToPaper = true;
            c.pages = Pages(name);
            return c;
        }

        static List<ComicPage> Pages(string name) {
            switch (name) {
                // Faces at the glass first; scrolling on brings up the big view of their backs.
                case DailyFish: return new List<ComicPage> {
                    One(P("12", ComicEnter.Pop, drift: .05f)),
                    One(P("13", ComicEnter.Bottom, drift: .06f))
                };
                case DailyCake: return new List<ComicPage> {
                    Two(P("18", ComicEnter.Left), P("19", ComicEnter.Right, ComicImpact.SpeedLines))
                };
                // Shoes, then the hem, then her reply as the animated panel.
                case DailyDress: return new List<ComicPage> {
                    Two(P("20", ComicEnter.Left, focus: new Vector2(.5f, .35f)), P("21", ComicEnter.Right)),
                    One(P("22", ComicEnter.Pop, video: "DressMove", drift: .03f))
                };
                // Template fallback for the growth reel: the painted stills with their rooms, no line-boil clips.
                case Growth: return new List<ComicPage> {
                    Two(P("28", ComicEnter.Left), P("29", ComicEnter.Right)),
                    Two(P("30", ComicEnter.Left), P("31", ComicEnter.Right)),
                    Two(P("32", ComicEnter.Left, video: "GalleryMove"), P("33", ComicEnter.Right))
                };
                case Reunion: return new List<ComicPage> {
                    Side(P("33A", ComicEnter.Left, focus: new Vector2(.45f, .5f)), P("33B", ComicEnter.Right, focus: new Vector2(.5f, .5f))),
                    Side(P("33C", ComicEnter.Left), P("33D", ComicEnter.Right, ComicImpact.Flash)),
                    Side(P("33E", ComicEnter.Left), P("33F", ComicEnter.Right, focus: new Vector2(.62f, .5f))),
                    Two(P("ExpoLin", ComicEnter.Left), P("ExpoXia", ComicEnter.Right)),
                    One(P("PhoneSleep", ComicEnter.Bottom, drift: .02f)),
                    One(P("PhoneMessage", ComicEnter.Pop, ComicImpact.Flash, drift: .04f))
                };
                default:
                    Debug.LogError("Unknown chapter comic: " + name);
                    return new List<ComicPage>();
            }
        }

        static ComicPanel P(string id, ComicEnter enter, ComicImpact impact = ComicImpact.None,
            string video = null, float drift = .035f, Vector2? focus = null) {
            var image = Resources.Load<Texture2D>(Art + id);
            if (image == null) Debug.LogError("Missing comic art: " + id);
            return new ComicPanel {
                id = id,
                image = image,
                video = video != null ? Resources.Load<VideoClip>(Art + video) : null,
                enter = enter,
                impact = impact,
                drift = drift,
                focus = focus ?? new Vector2(.5f, .5f)
            };
        }

        static ComicPage One(ComicPanel a) =>
            new ComicPage { layout = ComicLayout.Single, showOverview = false, panels = new List<ComicPanel> { a } };

        static ComicPage Two(ComicPanel a, ComicPanel b) =>
            new ComicPage { layout = ComicLayout.TwoStagger, slant = 5, panels = new List<ComicPanel> { a, b } };

        static ComicPage Side(ComicPanel a, ComicPanel b) =>
            new ComicPage { layout = ComicLayout.TwoSide, slant = 6, panels = new List<ComicPanel> { a, b } };
    }
}
