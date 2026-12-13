using System;
using UnityEngine;

namespace Wanxi.Credits {
    // Everything the end credits show, in both languages. The team edits
    // Assets/Resources/Credits/credits.json (same fields as below); when that file is missing the
    // built-in list here is used. Menu: Wanxi/制作人员名单/生成可编辑 credits.json
    [Serializable] public sealed class CreditLine {
        public string zh = "", en = "";
        public CreditLine() { }
        public CreditLine(string zh, string en) { this.zh = zh; this.en = en; }
    }

    [Serializable] public sealed class CreditPerson {
        public string zh = "", en = "";            // name in Chinese and in English
        public string roleZh = "", roleEn = "";    // optional detail under the name, e.g. 插画 / Illustration
        public string avatar = "";                 // Resources path of a square picture, e.g. Credits/Avatars/sun; empty = initials
    }

    [Serializable] public sealed class CreditSection {
        public string zh = "", en = "";            // heading, e.g. 美术 / Art
        public bool avatars = true;                // false = names only (thanks, tools, fonts)
        public CreditPerson[] people = new CreditPerson[0];
    }

    [Serializable] public sealed class CreditsData {
        public string music = "Credits/Musubi";        // Resources path of the ending song (no extension); its length sets the scroll speed
        public float startDelay = 2.5f;                // seconds of music before the list starts to move
        public float holdSeconds = 18f;                // the closing card sits centred this long before the song ends
        public string logo = "";                       // Resources path of a logo picture; empty = the title in text
        public CreditLine title = new CreditLine("晚熙", "Wanxi");
        public CreditLine subtitle = new CreditLine("六章试玩版", "Six-chapter demo");
        public CreditSection[] sections = new CreditSection[0];
        public string[] artwork = new string[0];       // pictures that drift up beside the names
        public CreditLine closing = new CreditLine("感谢游玩", "Thank you for playing");

        public const string Resource = "Credits/credits";

        public static CreditsData Load() {
            var file = Resources.Load<TextAsset>(Resource);
            if (file != null) {
                try {
                    // Overwrite a fresh instance so fields left out of the file keep their defaults.
                    var data = new CreditsData();
                    JsonUtility.FromJsonOverwrite(file.text, data);
                    if (data.sections != null && data.sections.Length > 0) return data;
                } catch (Exception e) { Debug.LogError("credits.json could not be read: " + e.Message); }
            }
            return BuiltIn();
        }

        static CreditPerson P(string zh, string en, string roleZh = "", string roleEn = "") =>
            new CreditPerson { zh = zh, en = en, roleZh = roleZh, roleEn = roleEn };

        static CreditSection S(string zh, string en, bool avatars, params CreditPerson[] people) =>
            new CreditSection { zh = zh, en = en, avatars = avatars, people = people };

        // Placeholder names marked 待填 / TBD are for the team to replace in credits.json.
        public static CreditsData BuiltIn() => new CreditsData {
            sections = new[] {
                S("制作人", "Producer", true, P("成员姓名（待填）", "Member Name (TBD)")),
                S("策划与剧本", "Design & Story", true, P("成员姓名（待填）", "Member Name (TBD)")),
                S("美术", "Art", true, P("孙瑞阳", "Sun Ruiyang", "插画与分镜", "Illustration & storyboards"),
                    P("成员姓名（待填）", "Member Name (TBD)")),
                S("程序", "Programming", true, P("成员姓名（待填）", "Member Name (TBD)")),
                S("音乐与音效", "Music & Sound", true, P("孙瑞阳", "Sun Ruiyang", "作曲", "Composer"),
                    P("成员姓名（待填）", "Member Name (TBD)", "音效", "Sound effects")),
                S("指导老师", "Advisor", true, P("老师姓名（待填）", "Advisor Name (TBD)")),
                S("片尾曲", "Ending Song", false, P("「結び」 Ayumu Imazu", "\"Musubi\" by Ayumu Imazu")),
                S("特别鸣谢", "Special Thanks", false, P("（待填）", "(TBD)"), P("所有试玩并给出意见的朋友", "Everyone who played and gave feedback")),
                S("字体与工具", "Fonts & Tools", false, P("霞鹜文楷 Lite", "LXGW WenKai Lite (OFL)"), P("LeanTween", "LeanTween"),
                    P("ink", "ink by inkle"), P("Unity Screen Navigator", "Unity Screen Navigator"), P("Unity", "Made with Unity"))
            },
            artwork = new[] { "ComicPreview/12", "ComicPreview/18", "ComicPreview/21", "ComicPreview/22", "ComicPreview/30",
                              "ComicPreview/32", "ComicPreview/33D", "ComicPreview/ExpoXia" }
        };
    }
}
