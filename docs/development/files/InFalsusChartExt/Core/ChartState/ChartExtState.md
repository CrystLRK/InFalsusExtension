# ChartExtState

> 源码：`InFalsusChartExt/Core/ChartState/ChartExtState.cs`
> SHA256：`F621932A21378AE4541251402CD89E271109CEDF5BD2B10125BFD82270250305`
> 代码行数：926

## 1.0.0 分组透明度

Retains the alpha timeline per chart generation and invalidates it on reset or transform rollback. The public-to-Mod presentation query returns one for unconfigured groups.

Extension 1.0.0：在当前谱面发布后，HasGroupAlphaTarget(逻辑组 ID) 查询 SCN 5 显式目标，GroupAlphaAt(同一 ID, 作者毫秒) 读最终乘数。仅支持非主组，因子暂为 1 不抹除有效目标。两者复用已有谱代缓存，未更改 Alpha、隐藏、判定或载体语义。

分组场景控制只接入有效非主组。规则当前适用于 HIDEGROUP 和 Alpha；快照复制、恢复与查询均排除主组 0，Alpha 对它返回 1。轨道和 SCREEN 继续按自身无组参数的载体解释。

## 2026-12-08 分组透明度

HasGroupAlphaTargets 供 Track 跳过没有 Alpha 目标的普通 Hold 扫描。查询复用当前谱代时间线，主组及明文语义沿当前声明。
