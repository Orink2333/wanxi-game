# 晚熙 · Dusk & Night

当前交接版包含六章。天台牵手是第三章通往第四章的过场。打开 [标题页工作台说明](Tools/TitleDesk/README.md) 可独立编辑四套桌面。

[查看本地试玩说明](GameDemo/README.md) · [查看历史发布校验记录](Maintenance/github-publication.json)

## 目录

| 目录 | 内容 |
| --- | --- |
| `GameDemo/Wanxi` | Unity 工程：Assets、Packages、ProjectSettings |
| `GameDemo/Wanxi/Assets/ArtLibrary` | 当前团队原画源文件：桌面物件、两位主角、买花分层素材、分阶段 UI |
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

- **直接试玩**：打开 `GameDemo/Windows/Wanxi.exe`。
- **开发**：用 Unity **2022.3.62f3c1** 打开 `GameDemo/Wanxi`，入口为 `Assets/Scenes/MainMenu.unity`。首次导入会重新生成 Library。
- **构建**：在项目根目录运行 `./GameDemo/Build.ps1 -EditorPath '你的Unity.exe路径'`。脚本默认编辑器路径与临时构建日志位置可查看脚本参数。
- **验证**：运行 `./GameDemo/Test.ps1 -Comic` 检查新纳入的七幕，运行 `./GameDemo/Test.ps1` 检查独居与买花章节。
- **打包**：仅在明确要求制作供他人接收的压缩包时进行。

`Library`、临时录制帧、Python 环境、可下载模型、EXE 构建和 ZIP 均不进入 Git。

## 美术与权利

林晚独自生活阶段使用暖色纸面与单色线条；夏熙出现后进入淡水彩阶段；相恋后为全彩阶段。三套 UI 是对应阶段的不同设计，均保留。

原创剧本、角色、美术及用户提供的音乐不因上传 GitHub 而获得开源授权。第三方代码、字体、音效分别遵循其原有许可，详见 [THIRD_PARTY.md](THIRD_PARTY.md)。配乐制作参考文件与改编试听的公开发布权需另行确认。
