# StoryTransitionLaunchRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/StoryTransitionLaunchRuntime.cs`
> SHA256：`1EF3DD7B915F140EC2030675CD9111053054B29EA9432CB787C30A3522705474`
> 代码行数：754

剧情重演独立请求所有者：按明确自制谱和已确认重演开关复制原挑战/辅助游玩/剧情退出返回流程，保存请求源handle/实例与完整payload，保留视频/BGA、原模式与玩家操作权，晚回调核本请求。各TryStartReplay/TryHandleChallengePlay/Key/ResultsLeave、TryClaimReturn、Tick与Reset按原合同负责接入/输入恢复/原生根清理，不全局改正常剧情。

本轮只新增只读HasReloadBlocker=_current!=null，供完整重载入口保护仍有重演请求，不取消/清空或改写正常重演。请求未收束时按钮拒绝；T01/T11交叉验证。无新帧扫/状态写入，before/901daede完整回退。当前尚未实际验证新热重载/菜单，不改游戏安装。
