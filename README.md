# 晚熙 · Dusk & Night

基于 Unity 的 2D 叙事游戏。当前保留最新版 **0.23**，包含「林晚独自生活」与「互相试探·买花」两个可玩章节。

[下载最新版试玩与 Unity 工程](https://github.com/Orink2333/wanxi-game/releases/latest) · [查看发布校验记录](Maintenance/github-publication.json)

## 目录

| 目录 | 内容 |
| --- | --- |
| `GameDemo/Wanxi` | Unity 工程：Assets、Packages、ProjectSettings |
| `GameDemo/Wanxi/Assets/ArtLibrary` | 当前团队原画源文件：桌面物件、两位主角、买花分层素材、三阶段 UI |
| `GameDemo/Wanxi/Assets/Resources` | 当前游戏使用的美术、分层配置、音乐、音效与字体 |
| `Art` | 补充原画与最新美术审核稿；已与工程原画按内容去重 |
| `Design` | 剧本、可编辑脑图/流程图、讲稿 |
| `Audio` | 最新配乐完整版、短版及参考音源；游戏实际 BGM 位于 Resources/Music |
| `Trailer` | 当前宣传片分镜、制作脚本与最新预览 |
| `Tools/Audio` | 保留的音频制作脚本、音色和模型来源记录；依赖另行安装 |
| `GameDemo/Research` | 开源项目复用、许可、资源来源及实现记录 |
| `GameDemo/QA-StudioLife` | 最新双分辨率运行检查与截图 |
| `Maintenance` | 本次清理清单、原画去重记录与验证记录 |

## 运行与构建

- **直接试玩**：从 GitHub Releases 下载 Windows ZIP，完整解压后打开 `Windows/Wanxi.exe`。本地运行版位于 `GameDemo/Windows/Wanxi.exe`。
- **开发**：用 Unity **2022.3.62f3c1** 打开 `GameDemo/Wanxi`，入口为 `Assets/Scenes/MainMenu.unity`。首次导入会重新生成 Library。
- **构建**：在项目根目录运行 `./GameDemo/Build.ps1 -EditorPath '你的Unity.exe路径'`。脚本默认编辑器路径与临时构建日志位置可查看脚本参数。
- **验证**：运行 `./GameDemo/Test.ps1 -Width 1600 -Height 900` 与 `./GameDemo/Test.ps1 -Width 1280 -Height 800`。
- **打包**：完成验证后运行 `./GameDemo/Package.ps1`。Windows 和 Unity 工程 ZIP 放入 Releases，避免在 Git 历史保存重复二进制包。

`Library`、临时录制帧、Python 环境、可下载模型、EXE 构建和 ZIP 均不进入 Git。当前版本仅保留一套发布包。

## 美术与权利

林晚独自生活阶段使用暖色纸面与单色线条；夏熙出现后进入淡水彩阶段；相恋后为全彩阶段。三套 UI 是对应阶段的不同设计，均保留。

原创剧本、角色、美术及用户提供的音乐不因上传 GitHub 而获得开源授权。第三方代码、字体、音效分别遵循其原有许可，详见 [THIRD_PARTY.md](THIRD_PARTY.md)。配乐制作参考文件与改编试听的公开发布权需另行确认；仓库默认私有。

后续同步：运行 `./Publish-GitHub.ps1 -PublishRelease`。脚本复用 Git Credential Manager 中的 Orink2333 登录，在本次进程内读取现有 Windows 代理配置，检查私有仓库和压缩包校验值后上传。
