# ProfileSnapshot.cs

> 源码：`InFalsusChartExt/Binding/ProfileSnapshot.cs`
> SHA256：`0C1FE7CDE4605A08AD7A947D3074BD6C6F94E3C2E3BCC78DD6B8DAF4E79D2CC5`
> 代码行数：93

## 2026-12-14 启动映射

以游戏与元数据的双哈希唯一匹配索引，检查相对路径、目录链接、重复键、状态和正文。未知配置在安装前停止。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

先由游戏和元数据双哈希选出唯一 Profile。缺省沿用 IFCE.Runtime，layerCanvas 只取 IFCE.LayerCanvas。未知值或缺失模板停止绑定，工具和宿主共用选择规则。
