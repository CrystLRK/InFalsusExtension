# ReplayOrdinaryGroundRecording.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayOrdinaryGroundRecording.cs`
> SHA256：`DC2A966767C1B5D061F5CF9ACF8D587850E37C376BF4EEBDD891F4A931F884E3`
> 代码行数：181

向现有选项启动路径注册普通地面自制局录制来源。首次判定前已拥有真实安装的人工普通谱及判定者，记录实际六槽相位直至同局自然终点。拒绝不具备全段录制条件、暂停重置、时钟倒退、其他扩展判定来源和原因不明的终局。只有完全记录并确认自然终止时发布。

此注册源覆盖经冻结蓝图验证的 Tap、Hold、原生 Flick 和原生 SkyArea。场景和完局确认仍依原 _Oz / _uz 观察；混合原生谱仅允许 v2，任何输入链不满足即退役本局录制。含独立 Bomb 或 Skynote 的谱等待其消费者接入。纯地面仍保留旧回放路径。

已知 Bomb、Skynote 的谱面载体可通过既有六槽布局检查。两者均需要完整 v2，旧回退仍限原纯地面。

官谱与自制谱共用判定收据和终点判断。暂停挂起当前尝试，恢复第一条实际判定时续接。重开、换谱仍放弃旧实例。
