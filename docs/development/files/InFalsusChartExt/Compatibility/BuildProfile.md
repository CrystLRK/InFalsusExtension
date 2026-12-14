# BuildProfile.cs

> 源码：`InFalsusChartExt/Compatibility/BuildProfile.cs`
> SHA256：`89BBB54060F71DF34C320B8BC00693AF1A45FD6724D9DCD706F05575BFAC6399`
> 代码行数：300

## 2026-12-14 版本校验

启动时仍按 GameAssembly 和 metadata 两项 SHA256 选择一份配置，原布局和方法校验不变。SupportsFeature 检查当前配置的 verifiedFeatures 位集。未匹配、空表或未声明均关闭。启动日志中的 verifiedFeatures 为声明值，各入口仍独立核对所需能力及资源。

## 2026-12-14 启动映射

Detect 仅消费已选快照。当前配置、能力和已核验功能继续分别管理，保留布局和方法验证。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
