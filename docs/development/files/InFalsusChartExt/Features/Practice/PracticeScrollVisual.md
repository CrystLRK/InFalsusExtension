# PracticeScrollVisual.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeScrollVisual.cs`
> SHA256：`DA0443CE83E60B30CEB8E26140E05CBC94E0B707672EB9394589FE7563A286AE`
> 代码行数：126

## 2026-12-12 练习控制四项反馈修订

左右侧轨各自持有绘制前与绘制时属性块。读取原材质纹理缩放和横向偏移，仅更新启用与禁用纹理的纵向偏移。按真实帧间隔乘原深度的一半累计，每帧至多一次。暂停冻结。下一次绘制前或释放时核对两路值再归还。异常停止当局侧轨校正。
