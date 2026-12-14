# AutoplaySettingsPointer.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplaySettingsPointer.cs`
> SHA256：`F533E769999F7281C3B6F9A708FDA434003A7FE6642790FBD22C2E29F2BD8578`
> 代码行数：250

## 回放与设置输入（2026-12-10）

在当前音符设置页登记自有 UIButton，使用原游戏相机及碰撞层。原 SideCar 收到按下后暂存一次动作，由扩展主帧执行。视口变化才更新命中几何，并重放最近的鼠标移动。

## 2026-12-14 本轮变更与验证

Melon 的 TryCreate 仅首次局部注册 UIButtonSideCar。保留原投影、13 个碰撞体及离页释放。验证失焦重进。
