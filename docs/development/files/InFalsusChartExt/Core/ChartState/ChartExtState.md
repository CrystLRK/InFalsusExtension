# ChartExtState

> 源码：`InFalsusChartExt/Core/ChartState/ChartExtState.cs`
> SHA256：`29EB043576D8EE267A68F49F26C83E0A6E8D9984B9AA9F7D12E62F63AE1D20C7`
> 代码行数：958

## 1.0.0 分组透明度

Retains the alpha timeline per chart generation and invalidates it on reset or transform rollback. The public-to-Mod presentation query returns one for unconfigured groups.

Extension 1.0.0：在当前谱面发布后，HasGroupAlphaTarget(逻辑组 ID) 查询 SCN 5 显式目标，GroupAlphaAt(同一 ID, 作者毫秒) 读最终乘数。仅支持非主组，因子暂为 1 不抹除有效目标。两者复用已有谱代缓存，未更改 Alpha、隐藏、判定或载体语义。

分组场景控制只接入有效非主组。规则当前适用于 HIDEGROUP 和 Alpha；快照复制、恢复与查询均排除主组 0，Alpha 对它返回 1。轨道和 SCREEN 继续按自身无组参数的载体解释。

## 2026-12-08 分组透明度

HasGroupAlphaTargets 供 Track 跳过没有 Alpha 目标的普通 Hold 扫描。查询复用当前谱代时间线，主组及明文语义沿当前声明。

## 2026-12-10 回放定位与 SETCOLOR

按 COL 的可选样式槽读取原始色格式、独立边光、表面光纹和有符号时间，并随谱面快照保留。

## 2026-12-13 HUD、自由地键和自动游玩

新增 SceneHudDisplay 模式 7。仅该模式的 GroupId 存放 HUD 目标编号，不参与时间组绑定。

## 2026-12-13 启动立绘、时间组和连续渲染

沿角度字典传递两个独立布尔值，按时间组查询并沿既有生命周期释放。
