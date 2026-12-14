# PracticeOfficialSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialSelection.cs`
> SHA256：`09A1A726EA9A2C30FC29DFDA3DDA81E2BB4E61B0C9275A4C79FA32CE7209E8EE`
> 代码行数：90

仅在匹配 GameAssembly 和 metadata 的当前原版、实际选曲输入栈顶、非自制曲、真实四槽且原 _sN 允许播放时提供练习。令牌绑定选曲实例、场景、曲 ID、BaseName 和槽，读前后重认身份。过期则放弃并释放未移交的私有读取结果。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `PracticeOfficialSelection`。仅决定是否允许读取官谱选曲，槽位与自制曲目排除规则不变。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0069`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
