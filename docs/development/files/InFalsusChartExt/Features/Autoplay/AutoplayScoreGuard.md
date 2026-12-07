# AutoplayScoreGuard.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplayScoreGuard.cs`
> SHA256：`C1D29C35FB953CCAB95190A930B50F762487F040D0ED6832BAFFC7EDB4418729`
> 代码行数：254

既有 MarkUsed 首次实际使用锁存保留，结果标签按当时 scope 增加 SKY ONLY。没有新存档、计分或结果写入口，Off 及生命周期仍沿旧 guard。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

## 预测分显示

沿现有 MarkUsed 的真实自动行动记号增加只读消费的 UsedAutoplayThisChart，供预测 HUD 判定整局资格，和原 SuppressScores 设置独立。既有 BeginChartSession 重置该值；MarkUsed 早返回、save freeze、结果状态和存档逻辑原样。一个布尔赋值，无逐帧扫描。测试与回退见 implementation/assist/hud。
