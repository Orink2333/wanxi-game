# 动效交接 · Claude Opus 5.5

分支 `feat/wanxi-motion-effects-v2`，基线 `e2168ce`（`feat/home-lily-focus`，即 f678fd4 + 百合聚焦）。第一版基于 `f678fd4`，已由 Codex 在本地编译、出包并通过 Comic / 1600×900 / 1280×800 三项测试；v2 只多了与百合聚焦的冲突解决和一处时钟修正。本分支只做交接文件里的四块动效，新代码集中在 `Assets/Shell/Runtime/Motion/`，共享文件只做了小幅接入，下面逐条列出。v2 合并后请再跑一次编译和三项测试。

## 1. 主页物件悬停反馈 · `HomeHover.cs` + `DeskHover.shader`

- 悬停时用 `DeskObjectOwners` 从团队原画里抠出该物件：上抬约 4px、放大约 2.8%、纸色光晕描边、原位留一层淡影，另有手写小标签（设置 / 林晚 / 夏熙 / 此刻 / 百合）。进 0.16s，出 0.24s，可两件物件交叉过渡。
- 只在主页空闲时响应：`GameShell.Ready` 为假、开场未结束、不在 home 页时自动熄灭，不会和点击聚焦、设置本飞行抢画面。
- 手表悬停时，实时时钟数字跟着表一起抬起，避免数字错位。
- 减少动态效果：只保留光晕，不抬起。
- **百合已自动接入：** 百合热区走 `HomeHotspot`，会自动获得悬停效果和“百合”标签；百合聚焦属于 `PhotoFocus`，Esc 收回与悬停屏蔽都随照片聚焦一起生效，无需额外代码。
- 手表时钟只在悬停手表时由悬停层移动，其余时间交还给照片 / 百合聚焦的清桌动画控制。
- 标签文字在 `HomeHover.Labels`，`HomeHover.ShowLabels = false` 可只留光晕，等团队确认主页悬停参考页。

## 2. 第 6 章居中对比图淡入淡出 · `CenteredComparison.cs`

- 对比图不再左右并排，改为同一个居中画框里叠放，滚轮向下一格溶解到下一张，向上一格倒回；到最后一张后滚轮才翻页。从下一页倒回时落在最后一张。
- 溶解为重叠式（新图先到、旧图后走），新图 1.025→1 轻微落定，画框有一次呼吸；下方菱形圆点指示当前张。
- **漫画插帧**：`ComicPreview.CompareWithInserts(标题, 插帧表, 图...)`，`插帧表[i]` 是第 i 张到 i+1 张之间快速闪过的画（每帧 0.11s，翻书式硬切）。目前没有插帧素材，数据为空时直接溶解。素材到位后只需填 id。
- 新六章拼好后，原第 8、9 章的 `Compare(...)` 页自动用上这套效果，无需再改。

## 3. 第 5 章无字聊天节奏 · `WordlessChat.cs`

- 小夏红框靠左，小林绿框靠右。气泡里没有字，用横条表示长度。每次**有效点击**发送一条：先在发送方一侧出现“正在输入”跳点（时长 = 该条 `wait`），再从尾角弹出气泡；`tempo` 越高弹得越快，后段带轻微抖动。输入中或弹出中的点击一律忽略（`IgnoredClicks` 计数），所以连点不会跳条或重复发送。
- 长等待（`wait ≥ longWait`）在聊天里留一道淡分隔线。最后三条以“？”“？”“？？”收束，`Finished` 事件只触发一次，用来接争吵。
- 数据可调：放一个 `Resources/GameConfig/ChatRhythm.json`（字段见 `ChatBeat`：`sender`、`wait`、`length`、`tempo`、`mark`）即可覆盖默认节奏。**长等待后由谁先回复**目前暂定小林，待团队拍板。
- 为了能直接试玩，临时在原第 7 章“争吵”最前面插了一页 `Talk("无字的聊天", "26")`。Codex 合并新第 5 章时把这一页挪到原第 6 章内容之后、争吵之前即可。

## 4. Esc 层级与游戏内设置 · `EscapeRouter.cs` `ChapterPause.cs` `InGameSettings.cs`

- **一次 Esc 只关一层。** 各层按优先级登记：开场跳过 400 > 主页聚焦（照片 / 手表 / 百合）300 > 章节内弹层（便签、暂停面板）200 > 游戏内设置 100。最高的打开层吃掉这次按键；仍在动画中的层也吃掉按键，所以收回到一半不会顺带打开设置。没有任何层打开时才走场景兜底（主页：原 `Back()`；章节：打开游戏内设置）。
- **游戏内设置**：一本小设置本从上方落到页面中央（0.52s，带弧线、倾斜回正、纸页宽先到高后到，行内容错开淡入），背景压暗；Esc、“继续”或点空白处收起（0.36s）。打开期间章节暂停，关闭后从原处继续。场景不卸载，所以章节与互动进度原样保留。“返回章节”回到章节选择。纸面目前是代码画的占位，美术组的设置本到位后替换 `InGameSettings.Build` 里的卡片。
- **暂停接口（给 Codex 和玩法组件用）**：`ChapterPause.IsPaused`、`ChapterPause.Changed(bool)`、`ChapterPause.Delta`（暂停时为 0 的 unscaled delta）、`yield return ChapterPause.Wait(秒)`。新第 4 章冰箱便签、判定条也请用这三样计时，暂停时才会真正停住。
- 新弹层接入：`EscapeRouter.Register(this, EscapeRouter.PopupPriority, () => 是否打开, 关闭方法);`。场景兜底：`EscapeRouter.SetFallback(this, 动作);`。对象销毁后自动注销。

## 改动到的共享文件

| 文件 | 改动 |
| --- | --- |
| `GameShell.cs` | Awake 设置 Esc 兜底；BuildHome 建 `HomeHover`；`HomeHotspot` 末尾 `Track`；Update 去掉直接读 Esc |
| `OpeningSequence.cs` | 开场跳过改为登记 Esc 层 |
| `PhotoFocus.cs` / `WatchFocus.cs` | 去掉各自的 Esc 读取，改为登记聚焦层（v2 保留百合版 `SetPose`） |
| `ComicPreview.cs` | Esc → 游戏内设置；暂停感知（滚轮、视频、对白气泡、日记翻页）；`Spread` 新增 `Chat`、`Inserts`；对比页改用居中溶解；聊天页；QA 同步更新 |
| `StudioChapter.cs` / `StoryboardChapter.cs` | Esc 改走层级：先关便签 / 暂停面板，再开游戏内设置；暂停时不响应键盘翻页 |
| `GameBuild.cs` + `GraphicsSettings.asset` | 把 `Wanxi/DeskHover` 加进 Always Included Shaders |

## 待美术组 / 团队

- 第 6 章插帧素材；游戏内设置本正式纸面；主页悬停参考页（是否要标签、标签文字）。
- 聊天：长等待后由谁先回复；各条长度与节奏的最终值。

## 验收建议

1. 主页：开场中按 Esc 只跳过开场；照片放大后按 Esc 只收回照片；收回动画中再按 Esc 无反应；鼠标划过笔记本 / 手表 / 两张拍立得有上抬光晕，手表数字跟随。
2. 章节：Esc 打开设置本，聊天跳点、视频、对白气泡都停住；Esc 收起后从原处继续；连按 Esc 不会出现两层。
3. 第 6 章：对比页滚轮逐张溶解，最后一张再滚才翻页，向上能倒回。
4. 无字聊天：狂点也只按条发送，最后“？？”后出现可继续。
