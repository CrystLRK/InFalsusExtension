# StoryReplayNativeRoutePatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/StoryReplayNativeRoutePatch.cs`
> SHA256：`454149C6FCF1722EAAD7811F77C34048D39C064682D27AED42235736FDA5A39C`
> 代码行数：389

## 重演返回选曲

由当前重演请求确认返回所有权。结算、挑战页退出及游玩中退出共用已绑定的选曲加载回调。该回调调用选曲页原 _eVA，启动 _oc 协程恢复界面和输入。曲目由选曲页 Start 按保存的曲目 ID 恢复。只在已有加载回调中执行一次，复用原协程。
