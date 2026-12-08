# OrdinaryHoldVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/OrdinaryHoldVisualRuntime.cs`
> SHA256：`2C7D1D3A4817F209294F9D148D410F9E2981719E6F5AD9833792FCC539B6C37D`
> 代码行数：587

Steam 1.0.7 的 Track.Update 保留原判定、每轨按住反馈、原模板三片网格生成及回池行为。当前层只在现有 Track 后置读取由原 Track 已提交的三个地面 Hold 队列，每条与同轨实际出场列表中的 Hold 一一对应。入池机器码将该租约写入 FIFO 的尾部，列表分轨正序下发。借用前要求同一世代、队列确有更新、条数相等、每个租约组件唯一且对象和 Transform 身份一致。

仅非主组有角度的原正向 Hold 替换显示，复制原几何、材质和属性，并保留实际落点。队列中未配置角度的普通 Hold 不换显示，但仍参与顺序定位。正负及区间内停速沿已存在的有符号曲线路径。仅当副本整组已准备好才停交原 renderer，下一帧在原池复用前复原。逐池副本上限为该 Track 实际同时匹配峰值，退场释放，不增加全局 Hook 或改判定。未获得完整一一对应的池保留当帧原画面。实机像素、反馈及峰值帧耗尚待确认。
