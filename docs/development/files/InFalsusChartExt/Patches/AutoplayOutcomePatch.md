# AutoplayOutcomePatch.cs

> 源码：`InFalsusChartExt/Patches/AutoplayOutcomePatch.cs`
> SHA256：`C1BD6E90CEFE79B0CCFC3856A5DE4AAF2C72053FAE12CBF5AB2B8EB8DB191808`
> 代码行数：38

沿同一现有前后置，在原判定之间夹取已绑定手动局的地面槽和天空方向状态收据。前置观察在现有自动输入调用之后，后置观察在现有自动结果处理之前。空订阅只执行原逻辑。

显式 v2 播放的独立判定对象仅收预录输入，跳过该回放的录制和普通自动输入插入。其余判定对象继续既有补丁顺序。

确认为当前回放实例时，跳过既有自动输入和录制，保持回放驱动独占。
