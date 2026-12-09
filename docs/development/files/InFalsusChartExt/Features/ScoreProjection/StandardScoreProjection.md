# StandardScoreProjection.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/ScoreProjection/StandardScoreProjection.cs`
> SHA256：`E7FBC2ECA19B4907EBEB6F42AC1C582F4FFEF1590C468BC39734919F32351EF4`
> 代码行数：66

## 职责与入口

`StandardScoreSnapshot` 按值接收同一普通局、同一已发布编译代、原生消费完成后的编译记录数、分母、已处理数、六类计数和当前原分。调用方负责模式与相位门禁。本单元无 Unity、IL2CPP 或存档依赖。

`TryProject` 校验记录数、六桶计数、原生当前分，再按剩余全部 Shiny 计算终局目标。完全结算时返回已经交叉核对的当前分。空表、提前填满已判数造成的计数失配和已写整数分不一致均返回 false。

## 生命周期、性能与验证

调用时传当前快照；无静态可变状态、原生对象引用或生命周期订阅。纯算术 O(1)，热路径无集合或堆分配。输出只由调用方读取，本批未注册 HUD、设置或原生读取入口。0.5.0 安装与样本完整保留。外置实现记录及测试位于 extension_100_assessment_20261207/implementation/assist，源码回退 677907a。

## 判定池重建后的两种记录数

运行中的有效判定记录数用于分母、分数上限和剩余可判数，开局初始化总数用于原计分的全判定特例。两种记录数可以不同，当前实际分仍须按原公式回算一致。这一读取对普通进场与重演进场共用。
