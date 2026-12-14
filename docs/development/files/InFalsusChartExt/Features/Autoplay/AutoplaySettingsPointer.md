# AutoplaySettingsPointer.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplaySettingsPointer.cs`
> SHA256：`FB8402B3F3D2F272CF552F23688ED84AAAB54034792408347D0F65D9E3D8BCC8`
> 代码行数：247

## 回放与设置输入（2026-12-10）

在当前音符设置页登记自有 UIButton，使用原游戏相机及碰撞层。原 SideCar 收到按下后暂存一次动作，由扩展主帧执行。视口变化才更新命中几何，并重放最近的鼠标移动。

## 2026-12-14 本轮变更与验证

Melon 的 TryCreate 仅首次局部注册 UIButtonSideCar。保留原投影、13 个碰撞体及离页释放。验证失焦重进。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `AutoplaySettingsPointer`。设置页指针仍要求核心布局通过。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0110`, `IfceRef0091`, `IfceRef0140`, `IfceRef0144`, `IfceRef0234`, `IfceRef0235`, `IfceRef0236`, `IfceRef0237`, `IfceRef0238`, `IfceRef0239`, `IfceRef0240`, `IfceRef0241`, `IfceRef0242`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
