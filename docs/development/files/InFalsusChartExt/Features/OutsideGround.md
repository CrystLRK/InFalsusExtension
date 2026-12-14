# OutsideGround.cs

> 源码：`InFalsusChartExt/Features/OutsideGround.cs`
> SHA256：`51020B5DC437DB8F188DFB66768C604D4844E30C9497885CA8CF8008AB0372D5`
> 代码行数：197

## 2026-12-14 本轮变更与验证

Create 与 Bind 在编译后绑定被分流的无轨键。Current 复核播放器、编译对象与代次。Advance 用两个优先队列按实际到期顺序消费。Step 重读 _XC 和当前池，提交无轨表现，失败回滚，最后一点退休。空间随目标数量变化，单点调度对数成本。验证换池、暂停、跨帧、重试、手动、自动与回放。
