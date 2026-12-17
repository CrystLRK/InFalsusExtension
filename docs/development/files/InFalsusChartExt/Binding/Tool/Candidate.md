# Candidate.cs

> 源码：`InFalsusChartExt/Binding/Tool/Candidate.cs`
> SHA256：`071C3BBDD84FA44B49655CE6871D37C97571279C9621AB12C3DDE927D5AEA120`
> 代码行数：208

## 2026-12-14 启动映射

离线读取游戏、加载器包装、带模板的受信模组与参考配置，输出待审配置、索引增量及差异。空授权，禁止覆盖，取消清理临时输出。方法候选需人工检查。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

先由游戏和元数据双哈希选出唯一 Profile。缺省沿用 IFCE.Runtime，layerCanvas 只取 IFCE.LayerCanvas。未知值或缺失模板停止绑定，工具和宿主共用选择规则。

## 2026-12-17 自制曲库启动闪退

生成新版本候选时移除 ChartMethods，防止参考版本编号被误用。未复核前不启用。
