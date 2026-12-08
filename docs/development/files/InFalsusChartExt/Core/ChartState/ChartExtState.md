# ChartExtState

## 1.0.0 分组透明度

Retains the alpha timeline per chart generation and invalidates it on reset or transform rollback. The public-to-Mod presentation query returns one for unconfigured groups.

Extension 1.0.0：在当前谱面发布后，HasGroupAlphaTarget(逻辑组 ID) 查询 SCN 5 显式目标，GroupAlphaAt(同一 ID, 作者毫秒) 读最终乘数。支持 0，因子暂为 1 不抹除目标。两者复用已有谱代缓存，未更改 Alpha、隐藏、判定或载体语义。
