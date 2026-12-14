# PracticeScrollVisual.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeScrollVisual.cs`
> SHA256：`88ECDA40E09310BCF5DA951FA9E33A6C18EDF4D75882FDDC8A2B7C9B63653307`
> 代码行数：126

## 2026-12-12 练习控制四项反馈修订

左右侧轨各自持有绘制前与绘制时属性块。读取原材质纹理缩放和横向偏移，仅更新启用与禁用纹理的纵向偏移。按真实帧间隔乘原深度的一半累计，每帧至多一次。暂停冻结。下一次绘制前或释放时核对两路值再归还。异常停止当局侧轨校正。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0326`, `IfceRef0327`, `IfceRef0328`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
