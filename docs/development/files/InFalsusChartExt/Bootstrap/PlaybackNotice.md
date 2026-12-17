# PlaybackNotice.cs

> 源码：`InFalsusChartExt/Bootstrap/PlaybackNotice.cs`
> SHA256：`EE14678C010D320F0693914DC6AA5CE9DF7F9EE5C383C69F5AFAA207623FD91F`
> 代码行数：67

## 2026-12-17 曲目列表、场景身份与失败提示

Report 记录文本与期限，Tick 每条只尝试创建一次非交互 Canvas，10 秒或 8 秒后撤下，Clear 可重复调用。每个持有者只记录一次 UI 异常，失败保留原错误日志。检查重入与退出。
