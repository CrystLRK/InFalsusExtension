# RdAutoplayRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/RdAutoplayRuntime.cs`
> SHA256：`53DBCB2176E0F9886E5138DFAB870CF52C4C36AB5AFB0FA99362835536B8EF00`
> 代码行数：282

Auto 地面成功注入后在既有 ReleaseAtMs 留待自然到期；-Infinity 专为空槽，有限负毫秒仍是实际待结算输入。Sky 跳过整段地面操作，天空定位和自有反馈沿现有 Tick。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

## 2026-12-13 HUD、自由地键和自动游玩

自动游玩复用同一游标调度，普通 Auto 地面输入保持原逻辑。
