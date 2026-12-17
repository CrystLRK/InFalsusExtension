# SpecialScreenTimeline.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenTimeline.cs`
> SHA256：`55D6954B8C8E61FD4E4C1F9BECFE1BA1DC8FB2E1EB9530C43E3E26A945DD8C67`
> 代码行数：115

## 职责与复核范围

图片或演出资源处理。核缺资源、原图尺寸和演出结束时的归还，渲染仅用匹配当前管线的资源。旧目录表不授权新管线。

相关类型包括 SpecialScreenTimeline, State。

复核入口包括 Evaluate, Stop, Common, Apply, Parameter, Clear。
