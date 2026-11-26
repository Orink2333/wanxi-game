# 清理与验证 · 2026-11-26

当前只保留 0.23。永久移除或缩减共 **5.69 GiB** 的旧文件与生成数据，包括项目旧稿、被覆盖的资源、重复压缩包、可重新生成的 Unity 缓存、临时录制帧与音频依赖环境。该数字包含 C 盘本游戏专用临时文件，不扣除新建 Git 数据库的占用。

- 双分辨率 1600×900、1280×800 各通过 335 项运行检查。
- 89 条原画源文件记录按 SHA-256 验证，保留完整原图。
- 当前 Windows ZIP 与 Unity ZIP 均重新打包并通过完整性校验。
- Library、下载模型、录制中间帧可重新生成，没有把它们当成项目源文件保留。

`cleanup-summary.json`：汇总、发布包哈希与验证结果。
`cleanup-deleted.json` / `cleanup-extra-plan.json` / `cache-deleted.json`：删除记录。
`originals-preserved.json`：旧文件到保留原画的逐项对应关系。
`folder-map.json`：目录分类迁移关系。
`audio-*-requirements.txt`：已移除 Python 环境的依赖版本记录。

删除脚本仅供此次本地操作，不能当作日常清理命令重复运行。后续请更新源工程，在构建和验证通过后替换唯一一套发布包。
