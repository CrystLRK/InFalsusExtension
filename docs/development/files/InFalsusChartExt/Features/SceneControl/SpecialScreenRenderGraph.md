# SpecialScreenRenderGraph.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenRenderGraph.cs`
> SHA256：`7DBCC88B8C017FE459A4F10AACABB928DEAB22E9F48398CB7D6609077D0211DA`
> 代码行数：158

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0130`, `IfceLookup0131`, `IfceRef0010`, `IfceRef0011`, `IfceRef0252`, `IfceRef0352`, `IfceRef0353`, `IfceRef0354`, `IfceRef0355`, `IfceRef0356`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。
