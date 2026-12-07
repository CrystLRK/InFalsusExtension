# StandardScoreProjection.cs

> 源码：`InFalsusChartExt/Features/ScoreProjection/StandardScoreProjection.cs`
> SHA256：`DAC9BECE9C5389F1F589E61B74311C7A4958DDDCCC69FFC524EA3240EE84317D`
> 代码行数：62

## 职责与入口

`StandardScoreSnapshot` 按值接收同一普通局、同一已发布编译代、原生消费完成后的编译记录数、分母、已处理数、六类计数和当前原分。调用方负责模式与相位门禁。本单元无 Unity、IL2CPP 或存档依赖。

`TryProject` 校验分母、六桶计数、原生当前分，再按剩余全部 Shiny 计算终局目标。完全结算时返回已经交叉核对的当前分。空表、提前填满已判数造成的计数失配和已写整数分不一致均返回 false。

## 生命周期、性能与验证

调用时传当前快照；无静态可变状态、原生对象引用或生命周期订阅。纯算术 O(1)，热路径无集合或堆分配。输出只由调用方读取，本批未注册 HUD、设置或原生读取入口。0.5.0 安装与样本完整保留。外置实现记录及测试位于 extension_100_assessment_20261207/implementation/assist，源码回退 677907a。
