# 0.19 桌面底图修复与便签点击

## 接入
- 内置 image_gen 编辑原主页，产出书本移走后的底图与透明书本。
- 资源：Assets/Resources/SettingsBook/desk-clean-plate.png、desk-book-cutout.png。
- 背景只在原书本及其阴影占用区域混合补图，其余像素继续用团队主页原画。图层只使用透明层的 alpha，书本颜色和线稿仍采样原图，避免改变团队笔触。
- 取消纯色多边形填补。原位置在飞行起点/终点恢复完整原图，运动中由补好的桌面和绘图板承接。
- 便签只接受鼠标点击，滚轮不打开、不关闭；移除拖拽触发。保留未读光效、悬停反馈与关闭按钮。

## 生成方式
内置 image_gen；编辑参考均为 Resources/HomeLayout/desk-layout.png。完整提示词见 prompts.json。透明层保持生成文件的 alpha，未用程序重绘或修改图像。

## 验证
双分辨率报告与截图在 QA-StudioLife；重点截图 02a2-notebook-lift-clean-background、studio-02c-note-wheel-no-open。

- 书本新旧图层交接时，底层实体书先达到不透明，再退去原图层，避免中间透出桌面、照片或控件。
- 最终两种分辨率各通过 293 项运行验证。
