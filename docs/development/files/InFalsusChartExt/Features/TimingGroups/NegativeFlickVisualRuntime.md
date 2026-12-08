# 具名平面 Flick 自有本体与地影

> 源码：`InFalsusExtension/InFalsusChartExt/Features/TimingGroups/NegativeFlickVisualRuntime.cs`
> SHA256：`831E6AE5E02B3CCC5D7313187678B22CDA8638D760DBC90D5ECBF1AB46F7F66D`
> 代码行数：434

真实调用入口仍为已有 Hb Spawn 分派和 TrackTick 后置。普通平面目标从 warp 之前的 GroupSlot 取作者时刻。按同一组轴和同一帧深度，在原 NotesContainer 下复制 Track.flickNoteShadowPrefab；以 case 8 的地面原点及中心定位，只设根宽度乘 4 与 X/Z 飞行位移，保持子层、材质、旋转和地面 Y。在同 slot 捕获后核 type/ID，并沿用 case 8 的已消耗／过线条件；沿既有 owner 显隐，过尾销毁，track 或谱代、编译代变更收束并重建。具名零角按原地影直线来向，三维载体由已有独立 owner 分流，无组继续原版；NOINPUT/NOCLIP 的已有生命周期继续归其专用 owner。

无需写原影子池、共享材质、任何判定槽或反馈字段。每可见目标至多一原模板实例，暖态不增加材质及列表分配；Home 每帧最多读一次。模板不可用或访问异常时仅退役该副本，停止按帧重试；现有本体继续由原自有 owner 处理。集成时核旧/新谱、左右 Flick、停/负速、组隐藏、过线与中退复用；GPU 和帧体验由用户在全版验收。

FlickV5 多层连续组 Alpha 和显式主组 Alpha 的平面分派未接入。
