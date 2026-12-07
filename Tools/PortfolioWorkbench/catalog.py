"""Build a portfolio inventory from the project's source and export folders."""

import hashlib
import os
import re
from collections import Counter
from mimetypes import guess_type
from pathlib import Path

VIDEO_EXTENSIONS = {".mp4", ".mov", ".webm", ".m4v", ".avi", ".mkv", ".wmv", ".mpeg", ".mpg"}
IMAGE_EXTENSIONS = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg", ".bmp", ".apng", ".avif", ".ico"}
SOURCE_EXTENSIONS = {".psd", ".psb", ".kra", ".clip", ".aseprite", ".tga", ".tif", ".tiff", ".blend", ".fbx", ".obj", ".glb", ".gltf", ".exr", ".xcf", ".ai"}
GIT_LIMIT = 100 * 1024 * 1024
ROOTS = ("Art", "Trailer", "Design", "GameDemo/Wanxi/Assets")
SKIPPED_DIRS = {".git", ".venv", "__pycache__", "node_modules", "Library", "Temp", "obj", "ThirdParty"}
GROUPS = ("团队上色分镜", "AI 分镜参考", "分镜原稿", "游戏美术", "团队原画", "视频", "其他视觉资料")


def describe(relative, preview):
    name = relative.as_posix()
    if preview == "video":
        if "/Work/" in name:
            return "视频", "剪辑片段", 8
        return "视频", "成片／实机", 1
    if name.startswith("Art/Originals/PV分镜_团队上色原稿/"):
        return "团队上色分镜", "团队原稿", 0
    if name.startswith("Trailer/Assignment08_Axure/美术参考/"):
        return "AI 分镜参考", "AI 参考图", 2
    if "/画风与角色参考/" in name and name.endswith("_已选.png"):
        return "AI 分镜参考", "已选 AI 参考", 3
    if "/草图/" in name:
        return "分镜原稿", "原始草图", 4
    if name.startswith("GameDemo/Wanxi/Assets/Resources/"):
        return "游戏美术", "游戏内资产", 6
    if name.startswith(("Art/Originals/", "Art/AdditionalOriginals/", "GameDemo/Wanxi/Assets/ArtLibrary/")):
        return "团队原画", "原画与素材", 5
    return "其他视觉资料", "项目素材", 7


def scan(project):
    """Deduplicate byte-identical copies and expose their paths on each card."""
    issues = []
    candidates = []
    def skipped(error):
        issues.append(os.path.relpath(error.filename, project))

    for base in ROOTS:
        for folder, dirs, files in os.walk(project / base, onerror=skipped):
            dirs[:] = [d for d in dirs if d not in SKIPPED_DIRS and not d.startswith(".")]
            for name in files:
                path = Path(folder, name)
                ext = path.suffix.lower()
                if ext not in VIDEO_EXTENSIONS | IMAGE_EXTENSIONS | SOURCE_EXTENSIONS:
                    continue
                relative = path.relative_to(project)
                try:
                    if not path.resolve().is_relative_to(project):
                        continue
                    stat = path.stat()
                except OSError:
                    issues.append(relative.as_posix())
                    continue
                preview = "video" if ext in VIDEO_EXTENSIONS else "image" if ext in IMAGE_EXTENSIONS else "source"
                group, label, priority = describe(relative, preview)
                shot = re.match(r"^(\d{2})_", path.name) if group in GROUPS[:3] else None
                candidates.append({
                    "id": hashlib.sha256(relative.as_posix().encode()).hexdigest()[:24],
                    "path": relative.as_posix(), "name": path.stem, "ext": ext[1:].upper(),
                    "size": stat.st_size, "modified": stat.st_mtime, "preview": preview,
                    "group": group, "label": label, "priority": priority,
                    "shot": int(shot[1]) if shot else None, "aliases": [],
                    "large": stat.st_size > GIT_LIMIT,
                })
    candidates.sort(key=lambda a: (a["priority"], a["shot"] or 100, a["path"].casefold()))
    sizes = Counter(a["size"] for a in candidates)
    seen = {}
    assets = {}
    for asset in candidates:
        if sizes[asset["size"]] > 1:
            try:
                with (project / asset["path"]).open("rb") as source:
                    digest = hashlib.file_digest(source, "sha256").hexdigest()
            except OSError:
                issues.append(asset["path"])
                continue
            if digest in seen:
                seen[digest]["aliases"].append(asset["path"])
                if asset["label"] == "已选 AI 参考":
                    seen[digest]["label"] = asset["label"]
                continue
            seen[digest] = asset
        if asset["group"] == "AI 分镜参考" and asset["shot"] and asset["label"] != "已选 AI 参考":
            asset["label"] = "待审 AI 参考"
        assets[asset["id"]] = asset
    return assets, sorted(set(issues))


def media_type(path, preview):
    if preview == "video":
        return {".mp4": "video/mp4", ".m4v": "video/mp4", ".mov": "video/quicktime",
                ".webm": "video/webm"}.get(path.suffix.lower(), "application/octet-stream")
    if preview == "image":
        return guess_type(path.name)[0] or "application/octet-stream"
    return "application/octet-stream"
