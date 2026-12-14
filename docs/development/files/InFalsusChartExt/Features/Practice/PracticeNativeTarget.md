# PracticeNativeTarget.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeTarget.cs`
> SHA256：`015D78618CF7F6F75FF8A33A0B51985BD7C8D94C15D0E0707EB4EDDF6B5C9698`
> 代码行数：191

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-13 跨侧键初始化

自制练习模型安装后检查本局跨侧键已恢复，失败由原练习加载流程收束。区间筛选仍先于编译，未改普通谱。

## 2026-12-13 启动立绘、时间组和连续渲染

按练习本次镜像装载，仅自制模型入作用域。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0009`, `IfceRef0034`, `IfceRef0056`, `IfceRef0057`, `IfceRef0064`, `IfceRef0065`, `IfceRef0069`, `IfceRef0070`, `IfceRef0071`, `IfceRef0073`, `IfceRef0088`, `IfceRef0116`, `IfceRef0117`, `IfceRef0118`, `IfceRef0128`, `IfceRef0318`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
