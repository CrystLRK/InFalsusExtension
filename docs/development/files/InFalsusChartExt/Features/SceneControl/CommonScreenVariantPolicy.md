# CommonScreenVariantPolicy.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenVariantPolicy.cs`
> SHA256：`3F51A9EE535BAAA1CB672FC9D4BF543496F5AAAD7F474DA56038795F7436EDF8`
> 代码行数：27

## 2026-12-14 版本校验

移除两处共用的游戏版本常量。公共 SCREEN 与轨道淡化分别读取已选配置，保留资源哈希、程序编号和变体表。

## 2026-12-14 启动映射

公共渲染资产的校验摘要由 TrackAssets 提供。材质变体限制保持。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
