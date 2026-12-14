# PracticeNativeInput.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeInput.cs`
> SHA256：`46F4B9C684AB0270628D586EB4635F4CDC918105E38B4210D07746912ABA4DDE`
> 代码行数：190

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-14 本轮变更与验证

Melon 仅首次注册临时解析输入签名，原练习键盘及鼠标生命周期不变。验证打开、拖动和失焦后恢复。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0111`, `IfceLookup0112`, `IfceLookup0113`, `IfceLookup0114`, `IfceRef0034`, `IfceRef0243`, `IfceRef0244`, `IfceRef0245`, `IfceRef0286`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
