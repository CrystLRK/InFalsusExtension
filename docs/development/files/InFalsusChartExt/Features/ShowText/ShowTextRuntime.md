# ShowTextRuntime.cs

> 源码：`InFalsusChartExt/Features/ShowText/ShowTextRuntime.cs`
> SHA256：`8E375E112A6493485129605B3A61C254C10695A68E1B58FA26963DD77BC98D91`
> 代码行数：1936

## 2026-12-12 练习与回放游标、预览表演

在独立 GUI 回调使用实际已经显示的预览时刻，退出时继续取原判定时钟。

## 2026-12-14 字形及录制诊断

CreateFast 在指定家族后按完整原文选择，逐字显现不重选，旧 GUI 复用菜单字体。测试作者字体优先、逐字、预览倒退及切歌。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0084`, `IfceRef0224`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新包装器映射判定时钟，读取秒值并保留调用方的毫秒换算，原有状态和退出清理不变。

## 2026-12-17 天空区、Line 和 SHOWTEXT

LayerCanvas 的 IMGUI 回退和错误详情只在 Repaint 走 GUIStyle.Draw，避开 DoLabel 空实现。保留 FastText 优先、旧版 GUI.Label、按钮输入和异常时矩阵与深度恢复。验证整行、逐字、阴影和切谱。

## 2026-12-18 LayerCanvas 字形阴影与判定文字取证

1.5 的 OnGUI 按事件键驱动 DrawLayerFast。CreateFast 只为启用的阴影创建同一字体的同级文字副本，按正文排序层后置。DrawLayerPart 共享可见子串、旋转和字距，以可见边界中心同步投影，按 shadowScaleX/Y 与屏幕向下偏移定位。ShadowTint 将颜色 Alpha、强度和渐隐相乘。备用 DrawLayerLabel 与 DrawGlyphBatch 先绘阴影再绘正文，按相同矩形布局，恢复 GUI 状态。

CheckBounds 在非空可见时分事件分通道按帧统计。超过 12 帧无有效边界，或所需副本创建、投影、写入失败，清掉本局 FastText 对象并按原时钟和样式整体转 IMGUI。回跳重置活动事件与计数，切谱或卸载释放对象并允许下局重试。仅复用事件内对象和逐字缓冲，未开启不创建阴影对象。验证整行、逐字、透明与空白、叠加、回跳、无残影、旧模板及回退。
