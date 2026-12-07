"use strict";

const byId = id => document.getElementById(id);
const pageSize = 24;
const selectionKey = "wanxi-portfolio-selection";
const jobKey = "wanxi-portfolio-job";
const state = { assets: [], byId: new Map(), groups: [], picked: new Set(),
  page: 1, filter: "全部素材", visible: [], uploadSnapshot: [], busy: false, previewAsset: null };

function node(tag, className, content) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (content !== undefined) element.textContent = content;
  return element;
}

function bytes(value) {
  if (value >= 2 ** 30) return (value / 2 ** 30).toFixed(2) + " GiB";
  if (value >= 2 ** 20) return (value / 2 ** 20).toFixed(1) + " MiB";
  if (value >= 1024) return (value / 1024).toFixed(0) + " KiB";
  return value + " B";
}

function pickedAssets() {
  return [...state.picked].map(id => state.byId.get(id)).filter(Boolean);
}

function rememberSelection() {
  localStorage.setItem(selectionKey, JSON.stringify([...state.picked]));
}

function button(name, className, action) {
  const el = node("button", className, name);
  el.type = "button";
  el.addEventListener("click", action);
  return el;
}

function browse(asset) {
  state.previewAsset = asset;
  byId("preview-name").textContent = asset.name;
  byId("download").href = "/download/" + asset.id;
  const slot = byId("preview-media");
  if (asset.preview === "source") {
    slot.replaceChildren(node("p", "", "可下载原文件查看此格式。"));
  } else if (asset.preview === "video") {
    const video = node("video");
    video.controls = true;
    video.preload = "metadata";
    video.poster = "/poster/" + asset.id;
    video.src = "/media/" + asset.id;
    video.addEventListener("error", () => {
      slot.replaceChildren(node("p", "", "浏览器无法播放此文件，可下载原视频。"));
    });
    slot.replaceChildren(video);
  } else {
    const img = node("img");
    img.alt = asset.name;
    img.src = "/media/" + asset.id;
    img.addEventListener("error", () => slot.replaceChildren(node("p", "", "此图无法在浏览器预览，可下载原文件。")));
    slot.replaceChildren(img);
  }
  const info = byId("preview-info");
  info.replaceChildren(node("p", "", asset.label + " · " + asset.ext + " · " + bytes(asset.size)),
    node("p", "", asset.path));
  if (asset.aliases.length) {
    const detail = node("details");
    detail.append(node("summary", "", "相同文件的其他位置（" + asset.aliases.length + "）"));
    for (const path of asset.aliases) detail.append(node("p", "", path));
    info.append(detail);
  }
  updatePreviewButton();
  byId("preview").showModal();
}

function updatePreviewButton() {
  if (state.previewAsset) {
    byId("preview-select").textContent = state.picked.has(state.previewAsset.id) ? "移出待上传" : "加入待上传";
  }
}

function assetCard(asset) {
  const selected = state.picked.has(asset.id);
  const card = node("article", "card" + (selected ? " chosen" : ""));
  card.dataset.id = asset.id;
  const cover = button("", "thumbnail", () => browse(asset));
  cover.setAttribute("aria-label", "预览 " + asset.name);
  const placeholder = node("span", "placeholder", asset.ext);
  cover.append(placeholder);
  if (asset.preview !== "source") {
    const img = node("img");
    img.alt = "";
    img.loading = "lazy";
    img.addEventListener("load", () => {
      img.classList.add("loaded");
      placeholder.hidden = true;
    });
    cover.append(img);
    img.src = (asset.preview === "image" ? "/media/" : "/poster/") + asset.id;
  }
  if (asset.preview === "video") cover.append(node("span", "play", "▶ 视频"));
  const pick = node("label", "pick");
  const check = node("input");
  check.type = "checkbox";
  check.checked = selected;
  check.setAttribute("aria-label", "勾选 " + asset.name);
  check.addEventListener("change", () => setPicked([asset.id], check.checked));
  pick.append(check);
  const content = node("div", "card-content");
  const title = button(asset.name, "card-title", () => browse(asset));
  title.title = asset.name;
  const meta = node("p", "card-meta");
  const tone = asset.group === "团队上色分镜" ? " team" : asset.label.startsWith("待审") ? " pending" : "";
  meta.append(node("span", "chip" + tone, asset.label), node("span", "", asset.ext), node("span", "", bytes(asset.size)));
  if (asset.large) meta.append(node("span", "chip", "LFS"));
  content.append(title, meta);
  card.append(cover, pick, content);
  return card;
}

function setPicked(ids, value) {
  for (const id of ids) {
    if (value) state.picked.add(id);
    else state.picked.delete(id);
  }
  rememberSelection();
  for (const card of byId("asset-grid").children) {
    const selected = state.picked.has(card.dataset.id);
    card.classList.toggle("chosen", selected);
    card.querySelector("input").checked = selected;
  }
  renderTray();
  updatePreviewButton();
}

function renderTray() {
  const assets = pickedAssets();
  const total = assets.reduce((sum, asset) => sum + asset.size, 0);
  byId("selected-count").textContent = assets.length;
  byId("selected-size").textContent = bytes(total);
  byId("clear").disabled = !assets.length;
  byId("review-upload").disabled = !assets.length || state.busy;
  byId("large-info").hidden = !assets.some(asset => asset.large);
  const tray = byId("selection");
  tray.replaceChildren();
  if (!assets.length) tray.append(node("p", "", "勾选素材右上角，即可加入上传清单。"));
  for (const asset of assets) {
    const row = node("div", "selection-row");
    const title = button(asset.name, "card-title", () => browse(asset));
    title.title = asset.name;
    const remove = button("×", "ghost", () => setPicked([asset.id], false));
    remove.setAttribute("aria-label", "移除 " + asset.name);
    row.append(title, remove);
    tray.append(row);
  }
  const all = state.visible.length && state.visible.every(asset => state.picked.has(asset.id));
  byId("select-page").textContent = all ? "取消本页" : "全选本页";
}

function renderFilters() {
  const counts = new Map();
  for (const asset of state.assets) counts.set(asset.group, (counts.get(asset.group) || 0) + 1);
  const nav = byId("filters");
  nav.replaceChildren();
  for (const group of ["全部素材", ...state.groups]) {
    const filter = button("", "filter", () => {
      state.filter = group;
      state.page = 1;
      renderFilters();
      renderGallery();
    });
    filter.setAttribute("aria-current", String(group === state.filter));
    filter.append(node("span", "", group), node("span", "", group === "全部素材" ? state.assets.length : counts.get(group) || 0));
    nav.append(filter);
  }
}

function renderGallery() {
  const query = byId("search").value.trim().toLowerCase();
  const found = state.assets.filter(asset =>
    (state.filter === "全部素材" || asset.group === state.filter)
    && (!query || [asset.path, asset.group, asset.label, ...asset.aliases].join(" ").toLowerCase().includes(query)));
  const sorters = {
    name: (a, b) => a.name.localeCompare(b.name, "zh-CN", { numeric: true }),
    recent: (a, b) => b.modified - a.modified,
    size: (a, b) => b.size - a.size,
  };
  const sorter = sorters[byId("sort").value];
  if (sorter) found.sort(sorter);
  const maxPage = Math.max(1, Math.ceil(found.length / pageSize));
  state.page = Math.min(maxPage, state.page);
  state.visible = found.slice((state.page - 1) * pageSize, state.page * pageSize);
  byId("asset-grid").replaceChildren(...state.visible.map(assetCard));
  byId("listing-title").textContent = state.filter;
  byId("result-count").textContent = found.length + " 项";
  byId("empty").hidden = found.length > 0;
  byId("pagination").hidden = maxPage < 2;
  byId("page-number").textContent = state.page + " / " + maxPage;
  byId("previous").disabled = state.page === 1;
  byId("next").disabled = state.page === maxPage;
  byId("select-page").disabled = !state.visible.length;
  renderTray();
}

async function api(path, value) {
  const options = value === undefined ? {} : { method: "POST",
    headers: { "Content-Type": "application/json", "X-Workbench-Token": state.token },
    body: JSON.stringify(value) };
  const result = await fetch(path, options);
  const data = await result.json();
  if (!result.ok) throw new Error(data.message || "请求失败");
  return data;
}

async function readCatalog(refresh = false) {
  byId("refresh").disabled = true;
  try {
    const data = await (refresh ? api("/api/refresh", {}) : api("/api/catalog"));
    state.assets = data.assets;
    state.byId = new Map(data.assets.map(asset => [asset.id, asset]));
    state.groups = data.groups;
    state.token = data.token;
    state.picked = new Set([...state.picked].filter(id => state.byId.has(id)));
    rememberSelection();
    byId("repo").href = data.repository;
    const videos = data.assets.filter(asset => asset.preview === "video").length;
    const team = data.assets.filter(asset => asset.group === "团队上色分镜").length;
    byId("overview").textContent = `${data.assets.length - videos} 项美术 · ${videos} 个视频 · ${team} 张团队上色分镜`;
    const banner = data.assets.find(asset => asset.path.endsWith("13_鱼缸背影_v02.png"));
    if (banner) {
      byId("hero-art").src = "/media/" + banner.id;
      byId("hero-art").hidden = false;
    }
    const notice = byId("scan-issues");
    notice.hidden = !data.issues.length;
    notice.textContent = data.issues.length ? "有 " + data.issues.length + " 个位置暂时无法读取。" : "";
    notice.title = data.issues.join("\n");
    renderFilters();
    renderGallery();
  } catch (error) {
    byId("overview").textContent = "素材库读取失败。请刷新重试。";
    byId("scan-issues").hidden = false;
    byId("scan-issues").textContent = error.message;
  } finally {
    byId("refresh").disabled = false;
  }
}

function showJob(message, error = false) {
  byId("job-message").textContent = message;
  byId("job-message").classList.toggle("error", error);
}

async function followJob(job) {
  try {
    const status = await api("/api/upload/" + job);
    showJob(status.message, status.state === "error");
    if (status.state === "running") {
      setTimeout(() => followJob(job), 1800);
      return;
    }
    if (status.state === "done") {
      byId("view-upload").href = status.files;
      byId("create-pr").href = status.compare;
      byId("job-links").hidden = false;
    }
    sessionStorage.removeItem(jobKey);
  } catch (error) {
    showJob(error.message + "。如果刚重启过工作台，可先在仓库分支列表核对。", true);
    sessionStorage.removeItem(jobKey);
  }
  state.busy = false;
  renderTray();
}

byId("refresh").addEventListener("click", () => readCatalog(true));
byId("search").addEventListener("input", () => { state.page = 1; renderGallery(); });
byId("sort").addEventListener("change", () => { state.page = 1; renderGallery(); });
byId("select-page").addEventListener("click", () => {
  const ids = state.visible.map(asset => asset.id);
  setPicked(ids, !ids.every(id => state.picked.has(id)));
});
byId("clear").addEventListener("click", () => setPicked([...state.picked], false));
byId("previous").addEventListener("click", () => { state.page -= 1; renderGallery(); });
byId("next").addEventListener("click", () => {
  state.page += 1;
  renderGallery();
  byId("listing-title").scrollIntoView({ block: "nearest" });
});
byId("preview").addEventListener("close", () => byId("preview-media").replaceChildren());
byId("preview-select").addEventListener("click", () => {
  const id = state.previewAsset.id;
  setPicked([id], !state.picked.has(id));
});
byId("review-upload").addEventListener("click", () => {
  const assets = pickedAssets();
  state.uploadSnapshot = assets.map(asset => asset.id);
  byId("confirm-summary").textContent = `将这 ${assets.length} 项文件上传到 PortfolioWeb 的新分支。`;
  byId("confirm-files").replaceChildren(...assets.map(asset => node("li", "", asset.name + " · " + bytes(asset.size))));
  byId("confirm-large").hidden = !assets.some(asset => asset.large);
  byId("confirm").showModal();
});
byId("upload").addEventListener("click", async () => {
  if (state.busy) return;
  state.busy = true;
  byId("confirm").close();
  byId("job-links").hidden = true;
  showJob("正在准备本次上传…");
  renderTray();
  try {
    const result = await api("/api/upload", { ids: state.uploadSnapshot });
    sessionStorage.setItem(jobKey, result.job);
    followJob(result.job);
  } catch (error) {
    showJob(error.message, true);
    state.busy = false;
    renderTray();
  }
});

try {
  state.picked = new Set(JSON.parse(localStorage.getItem(selectionKey) || "[]"));
} catch {
  state.picked = new Set();
}
const activeJob = sessionStorage.getItem(jobKey);
if (activeJob) {
  state.busy = true;
  followJob(activeJob);
}
readCatalog();
