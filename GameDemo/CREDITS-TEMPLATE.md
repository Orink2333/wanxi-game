# 结尾制作人员名单模板

经典的从下往上滚动的名单，中英双语，滚动速度按结尾曲长度自动计算：名单滚完、最后一张卡片停在屏幕正中时，离曲子结束正好还剩 `holdSeconds` 秒。名单两侧会有游戏里的插画做成的拍立得，比名字滚得慢一点（视差）。

## 片尾曲

片尾曲用 Ayumu Imazu 的「結び」。把音频文件改名为 `Musubi.mp3`（或 `.ogg`、`.wav`），放进 `Assets/Resources/Credits/`，导入时会自动设成流式加载。
这首是商业歌曲，`.gitignore` 默认不把它提交进公开仓库，每台电脑各自放一份。确认拿到使用授权后，再决定要不要提交。
换歌时只改 `music` 字段；滚动速度会按新曲子的长度自动重算。

## 改名单：只改 `Assets/Resources/Credits/credits.json`

```json
{
    "music": "Credits/Musubi",           // 片尾曲（Resources 路径，不带扩展名）
    "startDelay": 2.5,                   // 音乐开始几秒后名单才开始动
    "holdSeconds": 18,                   // 最后一张卡片停住后，曲子还要放多久
    "logo": "",                          // 留空就用文字标题；填图片路径则显示 Logo
    "title":    { "zh": "晚熙", "en": "Wanxi" },
    "subtitle": { "zh": "六章试玩版", "en": "Six-chapter demo" },
    "sections": [
        { "zh": "美术", "en": "Art", "avatars": true, "people": [
            { "zh": "孙瑞阳", "en": "Sun Ruiyang", "roleZh": "插画与分镜", "roleEn": "Illustration & storyboards",
              "avatar": "Credits/Avatars/sun" }
        ] },
        { "zh": "特别鸣谢", "en": "Special Thanks", "avatars": false, "people": [ { "zh": "…", "en": "…" } ] }
    ],
    "artwork": [ "ComicPreview/12", "ComicPreview/18" ],
    "closing": { "zh": "感谢游玩", "en": "Thank you for playing" }
}
```

- 现在名单里写着「成员姓名（待填）/ Member Name (TBD)」的地方，都要换成真实姓名。
- **头像**：把方形图片放进 `Assets/Resources/Credits/Avatars/`，`avatar` 填 `Credits/Avatars/文件名`（不带扩展名）。不是正方形会自动居中裁成圆形。留空时显示名字首字加彩色圆底。
- `avatars: false` 的分组只列名字，适合鸣谢和字体、工具。
- 一组超过 3 个人会自动换行，每行最多 3 人。
- 文件丢了或者格式写错时，会退回代码里的内置名单（`CreditsData.BuiltIn`）。菜单 **Wanxi/制作人员名单/生成可编辑 credits.json** 可以重新生成一份。

## 播放

```csharp
Wanxi.Credits.CreditsRoll.Play();   // 读 credits.json
Wanxi.Credits.CreditsRoll.Play(Wanxi.Credits.CreditsData.Load(), () => SceneManager.LoadScene("MainMenu"));
```

- **快进**：右下角 ▶▶ 按钮或 F 键切换 4 倍速；按住鼠标、空格、回车或 → 键时也会快进，松开就恢复。快进时音乐音量压低，结束快进后音乐会跳到名单当前的位置，两边保持同步。
- 最后一张卡片停住后点一下就返回；曲子放完会出现「点击返回 · Click to return」。
- 播放期间游戏原有的背景音乐淡出（`WanxiMusic.Duck`），结束后恢复。
- 遵守 `ChapterPause`：设置本打开时名单和音乐都会暂停。

## 预览与测试

- 菜单 **Wanxi/制作人员名单/打开示例场景**，直接 Play。
- 出包后：`.\Test.ps1 -Credits`。程序会加速播放并检查以下几点：
  - 滚动时长与曲长一致；
  - 快进约 4 倍速，快进结束后音乐与名单重新对齐；
  - 每个分组标题都滚过屏幕；
  - 最后一张卡片停在屏幕中央；
  - 背景乐先淡出、结束后恢复。

  截图保存在 `QA-StudioLife/credits-*.png`。
