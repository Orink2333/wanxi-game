"""Publish selected source files in an isolated clone of the portfolio repo."""

import json
import os
import re
import shutil
import subprocess
import tempfile
import uuid
from datetime import datetime
from pathlib import Path
from urllib.parse import quote

from catalog import GIT_LIMIT

REPOSITORY = "https://github.com/guangyu17/PortfolioWeb"
SECTIONS = {
    "团队上色分镜": "storyboards-team", "AI 分镜参考": "storyboards-ai",
    "分镜原稿": "storyboards-sketches", "游戏美术": "game-art",
    "团队原画": "original-art", "视频": "video", "其他视觉资料": "visuals",
}
WINDOW_FLAGS = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0


def git(cwd, *args, timeout=300):
    env = os.environ.copy()
    for key in ("GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE", "GIT_PREFIX"):
        env.pop(key, None)
    env.update(GIT_TERMINAL_PROMPT="0", GIT_LFS_SKIP_SMUDGE="1")
    try:
        command = subprocess.run(
            ["git", *args], cwd=cwd, env=env, capture_output=True,
            encoding="utf-8", errors="replace", timeout=timeout, creationflags=WINDOW_FLAGS,
        )
    except FileNotFoundError as exc:
        raise RuntimeError("找不到 Git。安装 Git for Windows 后可重试。") from exc
    except subprocess.TimeoutExpired as exc:
        raise RuntimeError("等待 GitHub 响应超时。请检查连接后重试。") from exc
    if command.returncode:
        reason = command.stderr.strip() or command.stdout.strip()
        if re.search(r"(?i)(repository not found|not authorized|permission denied|could not read username|authentication failed|403|login)", reason):
            raise RuntimeError("GitHub 未授权本次访问。请在 Git Credential Manager 登录有 PortfolioWeb 写入权限的账号后重试。")
        # Never show a URL that may contain a credential returned by Git.
        reason = re.sub(r"https?://[^\s'\"<>]+", "[Git 地址]", reason)
        raise RuntimeError(reason[-740:] or "Git 命令失败，请检查 Git 与网络连接。")
    return command.stdout.strip()


def upload(project, assets, progress, repository=REPOSITORY):
    """Use separate Git/LFS storage. The source repository and default ref stay untouched."""
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S") + "-" + uuid.uuid4().hex[:6]
    branch = f"codex/wanxi-assets-{stamp}"
    destination = Path("portfolio-assets", "wanxi", stamp)
    sources = []
    for asset in assets:
        source = (project / asset["path"]).resolve(strict=True)
        if not source.is_relative_to(project) or not source.is_file():
            raise RuntimeError("有素材已移动，请刷新素材库后重新选择。")
        if source.stat().st_size != asset["size"]:
            raise RuntimeError("有素材已修改，请刷新素材库后重新选择。")
        sources.append((asset, source))
    large = any(asset["size"] > GIT_LIMIT for asset, _ in sources)
    if large:
        try:
            git(project, "lfs", "version")
        except RuntimeError as exc:
            raise RuntimeError("选择里有超过 100 MiB 的文件。请安装 Git LFS 后重试。") from exc

    with tempfile.TemporaryDirectory(prefix="wanxi-portfolio-") as folder:
        parent = Path(folder).resolve()
        work = parent / "repository"
        progress("正在连接作品集仓库")
        git(parent, "clone", "--quiet", "--depth=1", "--filter=blob:none", "--no-checkout",
            "--", repository + ".git", str(work))
        base = git(work, "symbolic-ref", "--short", "HEAD")
        git(work, "read-tree", "HEAD")
        if large:
            git(work, "lfs", "install", "--local")

        progress("正在整理所选文件和素材清单")
        package = work / destination
        package.mkdir(parents=True)
        manifest = []
        for index, (asset, source) in enumerate(sources, start=1):
            section = Path(SECTIONS[asset["group"]])
            if source.stat().st_size > GIT_LIMIT:
                section = Path("large") / section
            safe_name = re.sub(r"[\x00-\x1f<>:\"/\\|?*]", "_", source.name)
            relative = section / f"{index:03d}_{safe_name}"
            target = package / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, target)
            if target.stat().st_size != asset["size"]:
                raise RuntimeError("复制期间有素材发生变化，请刷新并重新上传。")
            manifest.append({
                "name": asset["name"], "category": asset["group"], "sourceType": asset["label"],
                "shot": asset["shot"], "file": relative.as_posix(), "bytes": asset["size"],
            })
        if large:
            (package / ".gitattributes").write_text("large/** filter=lfs diff=lfs merge=lfs -text\n", encoding="utf-8")
        (package / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        git(work, "add", "--force", "--", destination.as_posix())
        progress("正在生成素材提交")
        git(work, "commit", "--quiet", "-m", "Add selected Wanxi portfolio assets")
        commit = git(work, "rev-parse", "HEAD")
        progress("正在推送到 GitHub 新分支")
        git(work, "push", "--porcelain", "origin", f"HEAD:refs/heads/{branch}", timeout=1200)

    return {
        "branch": branch, "path": destination.as_posix(), "commit": commit,
        "files": f"{repository}/tree/{quote(branch, safe='/')}/{destination.as_posix()}",
        "compare": f"{repository}/compare/{quote(base, safe='/')}...{quote(branch, safe='/')}?expand=1",
    }
