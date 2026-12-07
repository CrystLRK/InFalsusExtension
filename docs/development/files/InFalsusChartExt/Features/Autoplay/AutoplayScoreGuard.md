# AutoplayScoreGuard.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplayScoreGuard.cs`
> SHA256：`25A76948F6A9EAEAACD2103760C49440DD25F9F12DE5E0CACDF6574E775BB328`
> 代码行数：250

既有 MarkUsed 首次实际使用锁存保留，结果标签按当时 scope 增加 SKY ONLY。没有新存档、计分或结果写入口，Off 及生命周期仍沿旧 guard。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。
