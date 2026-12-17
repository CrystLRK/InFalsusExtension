# Program.cs

> 源码：`InFalsusChartExt/Binding/Tool/Program.cs`
> SHA256：`5E825CAD9E1455944F6F46DC5D5B38D30A4A12DF06A75115E9427EE576F3BDC8`
> 代码行数：33

## 2026-12-14 启动映射

构建入口 expand 生成中间源码，pack 生成模组中性模板及对照清单。generate 由独立候选生成器处理。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

构建时独立展开两套命名表。BepInEx 传入 LayerCanvasInteropDir 后以新包装程序集额外编译 IFCE.LayerCanvas。仅编译选中的条件分支，运行时仍严格校验实际引用和输入重写。
