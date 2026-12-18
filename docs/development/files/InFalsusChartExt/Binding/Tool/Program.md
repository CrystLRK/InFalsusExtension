# Program.cs

> 源码：`InFalsusChartExt/Binding/Tool/Program.cs`
> SHA256：`3690A24906D525F07A2048BE15E94AD953673CB8FBCE34D823732A8679B1784C`
> 代码行数：43

## 2026-12-14 启动映射

构建入口 expand 生成中间源码，pack 生成模组中性模板及对照清单。generate 由独立候选生成器处理。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

构建时独立展开两套命名表。BepInEx 传入 LayerCanvasInteropDir 后以新包装程序集额外编译 IFCE.LayerCanvas。仅编译选中的条件分支，运行时仍严格校验实际引用和输入重写。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

expand 为 Melon 第二模板在编译时读取 MelonRef 覆盖项，拒绝未知槽位，不影响运行时或旧模板。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
