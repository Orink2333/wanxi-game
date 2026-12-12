# 漫画过场模板 · 使用说明

分支 `feat/comic-template`，基于 `main` 的 `6ca099a`。参考《绝区零》主线过场漫画的表现：格子沿斜边依次滑入，镜头在整页上移动到当前格，旧格变暗，分层视差，冲击格震屏、闪白、速度线，一页结束后拉远看整页，再把整页甩开翻到下一页。

代码在 `Assets/ComicTemplate/`，和现有章节互不依赖，只用到 `Wanxi.Game` 里的暂停、Esc 和字体。

## 美术组怎么填

1. Unity 菜单 **Wanxi → 漫画过场 → 新建空白过场**，会在 `Assets/Resources/ComicCutscenes/` 生成一个过场资产。也可以先点 **生成示例过场 Demo.asset**，照着示例改。
2. 选中资产，在 Inspector 里按页添加 `Pages`，每页添加 `Panels`，把 **16:9 横版图** 拖进每格的 `Image`。一张图就是一格。
3. 其余都有默认值，可以不填：

| 字段 | 作用 | 默认 |
| --- | --- | --- |
| 页 · `Layout` | 版式：单格整页、上下两格、左右两格、上一大下两小、左一大右两小、三竖条、四格 | 自动（按格数选） |
| 页 · `Slant` | 分格斜切角度，0 为直线 | 6° |
| 页 · `Show Overview` | 本页最后一格后，镜头拉远看整页 | 开 |
| 格 · `Enter` | 入场方向：从左、右、上、下，或原地放大 | 自动（按格子在页面上的位置） |
| 格 · `Impact` | 冲击：震屏、闪白、速度线，可多选；「重击」三样全开并加一下弹跳 | 无 |
| 格 · `Focus` | 格子不是 16:9 时，图片裁切保留的焦点 | 居中 |
| 格 · `Zoom` / `Drift` | 镜头对准时额外推近 / 停留时缓慢推近的幅度 | 1 / 0.035 |
| 格 · `Layers` | 可选的抠图透明层（人物、前景），按 `Depth` 做视差；勾 `Break Frame` 可伸出格外（破框） | 无 |
| 资产 · `Timing` | 入场、镜头、翻页时长，变暗程度，视差强度，格缝和描边宽度 | 见 Inspector |

一页最多放的格数由版式决定（单格 1、两格 2、三格 3、四格 4），多出来的格会被忽略并在 Console 提示。

## 程序怎么调用

```csharp
// 按名字播放 Resources/ComicCutscenes/ 下的资产
var player = ComicCutscenePlayer.Play("第一章开场", () => { /* 播完后 */ });
// 或直接传资产
ComicCutscenePlayer.Play(cutsceneAsset, OnCutsceneFinished);
```

- 点击、空格、回车、→、↓、滚轮向下推进；动画进行中按下只会加速，不会跳格。`A` 切换自动播放，右上角有「自动」「跳过」。
- 播放时尊重 `ChapterPause`（游戏内设置本打开时停住）。在章节里使用时 Esc 仍由章节处理；示例场景里 Esc 打开设置本，「返回章节」等于跳过。
- 可读状态：`IsFinished`、`PageIndex`、`PanelIndex`、`WaitingForInput`、`Finished` 事件。

## 示例与验收

- 菜单 **Wanxi → 漫画过场 → 打开示例场景**，直接 Play。没有 `Demo.asset` 时会用现有漫画图（01、02、04、30–33、33C、33D、27）拼一个 4 页 10 格的示例，四种版式和三种冲击都在里面。
- `GameBuild.Prepare` 会生成 `ComicTemplateDemo` 场景并加入构建。
- 自动检查：出包后在 `GameDemo` 运行 `.\Test.ps1 -Cutscene`，输出 `Comic cutscene validation passed` 即通过。它会快速自动播完示例，检查每格都出现、动画中按下不跳格、每页整页回看、冲击触发、镜头每格都有移动，并截图到 `GameDemo/QA-StudioLife/cutscene-*.png`。
- 网页预览（同一套参数的移植，用来先确认手感）：见对话里的「晚熙漫画过场模板预览」。

## 暂未做

- 文字（对白框、旁白、拟声字）：按要求暂不处理，以后可以作为格子的附加层加入。
- 每格的音效：可在 `Impact` 触发处接入。
