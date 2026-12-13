# 具名平面 Flick 自有本体与地影

> 源码：`InFalsusChartExt/Features/TimingGroups/NegativeFlickVisualRuntime.cs`
> SHA256：`601973CB46B6EB018F5683D10310A0032A0E7E498F8CF08E666F57A0E8E86C7C`
> 代码行数：465

真实调用入口为已有 Hb Spawn 分派和 TrackTick 后置。普通平面目标从 warp 之前的 GroupSlot 取作者时刻。按同一组轴和同一帧深度，在原 NotesContainer 下复制 Track.flickNoteShadowPrefab；以 case 8 的地面原点及中心定位，只设根宽度乘 4 与 X/Z 飞行位移，保持子层、旋转和地面 Y。在同 slot 捕获后核 type/ID，并沿用 case 8 的已消耗／过线条件；沿既有 owner 显隐，过尾销毁，track 或谱代、编译代变更收束并重建。具名零角按原地影直线来向，三维载体及 NOINPUT/NOCLIP 各归既有所有者。

显式具名 Alpha 目标在同一所有者按当前作者谱时采样 GroupAlphaAt。已知 D3D11 原模板的 FlickV5 背板用最终 _Opacity、Unlit 本体头用 _BaseColor，地影用原 _Color。正值在原 _N 提交宽度与淡化后写副本 renderer property block；完全透明时暂退役同一副本，恢复时从当前帧重算。原材质、原池和判定槽保持其所有权。每个副本仅建立一次材质绑定，复用一个写入用 property block，相同值无需重复提交。主组 0 按原生画面分派。

## 2026-12-08 分组透明度

普通自绘 Flick 与独立地影的材质操作移到 OwnedFlickOpacity。已有实体和判定时间保持。普通所有者统一处理本体和地影，内部视觉实例不重复写 Alpha。

## 2026-12-10 回放定位与 SETCOLOR

回放预览隐藏当前活动 Flick 及影子，留待正常绘制帧重新发布。

## 2026-12-13 启动立绘、时间组和连续渲染

组内 Flick 无影时省去地面投影，主体继续。
