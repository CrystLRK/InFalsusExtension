# BackgroundNativeHook.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Background/BackgroundNativeHook.cs`
> SHA256：`26069AF6FFB8FCF8980C9C7C5BB8E1392F919BF3EB5616737CA8079C480352D9`
> 代码行数：175

原生背景入口按当前图谱素材及一次性引用归属尝试自制背景。素材无效保持原函数返回。

一次性认领原版背景引用。PNG 继续直接交出贴图。MP4 准备期间先复制原背景材质，首帧由背景运行时发布。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0119`, `IfceLookup0120`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
