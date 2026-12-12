using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace Wanxi.ComicTemplate {
    // 漫画过场模板的数据。美术组只需要：新建一个 ComicCutscene（右键 Create > Wanxi > 漫画过场），
    // 按页添加格子，把 16:9 横版图拖进 image。版式、入场方向、镜头都有默认值，可以不改。
    // 放在 Assets/Resources/ComicCutscenes/ 下，就能用名字播放：ComicCutscenePlayer.Play("名字")。
    [CreateAssetMenu(menuName = "Wanxi/漫画过场 Comic Cutscene", fileName = "NewComicCutscene", order = 0)]
    public sealed class ComicCutscene : ScriptableObject {
        [Tooltip("页面纸色（格子之间的缝）")] public Color paper = new Color32(0xF6, 0xEE, 0xE3, 0xFF);
        [Tooltip("格子描边颜色")] public Color ink = new Color32(0x2D, 0x24, 0x22, 0xFF);
        [Tooltip("屏幕底色（翻页时露出）")] public Color backdrop = new Color32(0x1E, 0x19, 0x18, 0xFF);
        [Tooltip("翻页方向：向左甩开，或向上滚走（适合竖向阅读的章节）")] public ComicTurn turn = ComicTurn.Left;
        public ComicTiming timing = new ComicTiming();
        public List<ComicPage> pages = new List<ComicPage>();

        public int PanelCount {
            get { int n = 0; foreach (var p in pages) n += p.panels != null ? p.panels.Count : 0; return n; }
        }
    }

    public enum ComicLayout {
        [InspectorName("自动（按格数）")] Auto,
        [InspectorName("单格整页")] Single,
        [InspectorName("上下两格")] TwoStacked,
        [InspectorName("左右两格")] TwoSide,
        [InspectorName("上一大 + 下两小")] ThreeHero,
        [InspectorName("左一大 + 右两小")] ThreeSide,
        [InspectorName("三竖条")] ThreeStrips,
        [InspectorName("四格")] Four,
        [InspectorName("错落两格（接近 16:9）")] TwoStagger
    }

    public enum ComicTurn {
        [InspectorName("向左甩开")] Left,
        [InspectorName("向上滚走")] Up
    }

    public enum ComicEnter {
        [InspectorName("自动")] Auto,
        [InspectorName("从左")] Left,
        [InspectorName("从右")] Right,
        [InspectorName("从上")] Top,
        [InspectorName("从下")] Bottom,
        [InspectorName("原地放大")] Pop
    }

    [Flags]
    public enum ComicImpact {
        [InspectorName("无")] None = 0,
        [InspectorName("震屏")] Shake = 1,
        [InspectorName("闪白")] Flash = 2,
        [InspectorName("速度线")] SpeedLines = 4,
        [InspectorName("重击（全部）")] Hit = Shake | Flash | SpeedLines
    }

    [Serializable]
    public sealed class ComicPage {
        public ComicLayout layout = ComicLayout.Auto;
        [Tooltip("整页格子出完后，镜头拉远看一眼整页")] public bool showOverview = true;
        [Tooltip("整页斜切角度（度），0 为直线分格")] [Range(0, 12)] public float slant = 6f;
        public List<ComicPanel> panels = new List<ComicPanel>();
    }

    [Serializable]
    public sealed class ComicPanel {
        [Tooltip("这一格的 16:9 横版图")] public Texture2D image;
        [Tooltip("可选：格子落定后在格内播放的短视频，播完停在最后一帧；image 作为封面")] public VideoClip video;
        [Tooltip("可选：给程序用的编号（例如原图名），用于在图上叠加译文或修补")] public string id = "";
        [Tooltip("可选：抠好的透明图层（人物、前景），按深度做视差")] public List<ComicLayer> layers = new List<ComicLayer>();
        public ComicEnter enter = ComicEnter.Auto;
        public ComicImpact impact = ComicImpact.None;
        [Tooltip("图片裁切时保留的焦点（0~1），格子比例不是 16:9 时用")] public Vector2 focus = new Vector2(.5f, .5f);
        [Tooltip("镜头对准这一格时的额外推近，1 = 刚好装下这一格")] [Range(.8f, 1.6f)] public float zoom = 1f;
        [Tooltip("停留期间镜头缓慢推近的幅度")] [Range(0, .12f)] public float drift = .035f;
        [Tooltip("自动播放时停留秒数，0 = 用全局默认")] public float hold = 0;
    }

    [Serializable]
    public sealed class ComicLayer {
        public Texture2D texture;
        [Tooltip("视差深度：0 = 跟底图一起动，正数更靠前（动得更多），负数更靠后")] [Range(-1, 2)] public float depth = .6f;
        [Tooltip("破框：这一层不受格子边界裁切，可以伸出格外")] public bool breakFrame;
    }

    [Serializable]
    public sealed class ComicTiming {
        [Tooltip("格子斜切滑入")] public float enterSeconds = .48f;
        [Tooltip("镜头从一格移到下一格")] public float cameraSeconds = .72f;
        [Tooltip("翻到下一页")] public float pageSeconds = .65f;
        [Tooltip("自动播放每格默认停留")] public float autoHold = 1.8f;
        [Tooltip("旧格子变暗到的亮度")] [Range(.2f, 1)] public float dimTo = .6f;
        [Tooltip("旧格子褪向纸色而不是变暗（适合白底线稿）")] public bool dimToPaper;
        [Tooltip("视差强度（像素）")] public float parallax = 26f;
        [Tooltip("格子之间的缝（像素）")] public float gutter = 14f;
        [Tooltip("格子描边（像素）")] public float border = 4f;
    }
}
