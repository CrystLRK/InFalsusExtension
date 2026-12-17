# ShowTextRuntime.cs

> 源码：`InFalsusChartExt/Features/ShowText/ShowTextRuntime.cs`
> SHA256：`E858FEAAD0E9CC9D6193EAC7716DB6192A705AEE78520F1F836C460E1C2260A6`
> 代码行数：1549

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
