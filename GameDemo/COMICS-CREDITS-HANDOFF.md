# 晚熙｜第 4、6 章漫画与片尾交接

请从 [integration/wanxi-comics-credits](https://github.com/Orink2333/wanxi-game/tree/integration/wanxi-comics-credits) 评审整套改动。代码提交为 `5922602`。本分支基于 `main` 的回退提交 `91fde2a`，该基线的文件与 `19ccfcd` 一致。旧漫画分支已被回退，单独合它会漏掉改动。

## 获取分支

在已有仓库中执行以下命令。

```powershell
git fetch origin
git switch --track origin/integration/wanxi-comics-credits
```

也可在已有 `91fde2a` 的仓库中使用增量包。将 `wanxi-comics-credits.bundle` 放到当前目录后，执行以下命令。

```powershell
git fetch .\wanxi-comics-credits.bundle refs/heads/integration/wanxi-comics-credits
git switch -c integration/wanxi-comics-credits FETCH_HEAD
```

## 接入内容

- 第 4 章包含金鱼、蛋糕、试衣漫画，试衣镜里的头像气泡只弹一次。默认音乐音量由 65% 降至 40%，旧存档中仍为默认值的音乐音量同步迁移。
- 第 6 章包含成长胶片和重逢漫画，手机消息只显示英文。重逢结束后，`ComicPreview.ShowEnding()` 加载 `CreditsDemo`，播放双语名单。按钮或 F 键切换四倍速，片尾结束后可选 Replay 或 Main menu。
- 选章代码、音效文件和模板名单未另作调整。名单中仍有待填项，编辑入口为 `GameDemo/Wanxi/Assets/Resources/Credits/credits.json`。

## 构建与交接状态

用 Unity `2022.3.62f3c1` 打开 `GameDemo/Wanxi`。仓库和 bundle 均不含《結び》。请将本地 MP3 放到 `GameDemo/Wanxi/Assets/Resources/Credits/Musubi.mp3`，在 Inspector 确认 Load Type 为 Streaming。歌曲和对应的 .meta 均已忽略，请勿强制添加。

Windows 编译与出包成功。合并版验收已停止，尚未确认第六章到片尾的完整流程。建议优先从第六章进入重逢，检查片尾开始滚动、快进后音画同步和返回主菜单。单看名单可用 Unity 菜单「Wanxi → 制作人员名单 → 打开示例场景」。

片尾独立版曾出现 Esc 无法打开设置本、编辑器返回主菜单时粉色空屏。Windows 诊断包未复现空屏。隐藏窗口验收曾出现标题漏检和漫画预览超时，合并版仍需复核。
