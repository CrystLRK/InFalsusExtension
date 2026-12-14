# AutoplaySettingsPointer.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplaySettingsPointer.cs`
> SHA256：`B5404DA8976A9DD79D30A6724B91900D57BCC6564979EAB1A2233F86A2A6224F`
> 代码行数：247

## 回放与设置输入（2026-12-10）

在当前音符设置页登记自有 UIButton，使用原游戏相机及碰撞层。原 SideCar 收到按下后暂存一次动作，由扩展主帧执行。视口变化才更新命中几何，并重放最近的鼠标移动。

## 2026-12-14 本轮变更与验证

Melon 的 TryCreate 仅首次局部注册 UIButtonSideCar。保留原投影、13 个碰撞体及离页释放。验证失焦重进。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `AutoplaySettingsPointer`。设置页指针仍要求核心布局通过。
