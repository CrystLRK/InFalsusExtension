# PracticeNativeVisit.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeVisit.cs`
> SHA256：`64489B38948D3DC5874FBCFF9584D2150D3E719E88B83C6DAA3D31AF08AE1F77`
> 代码行数：787

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放游标、预览表演

实际播放或应用时提交区间，Esc 暂停并展开底栏。首次裁谱前保留完整音符和 Arc 几何，后续由当前场景绘制。

## 2026-12-12 练习预览与继续原局

练习会话分别保留选点、下一局草稿和当前局的范围、原倍速及判定时间。AdvanceGame 在菜单接受预览、StartFromA 或继续。StartFromA 按 A/B 创建新尝试，空段不释放暂停局。StartOrResumeAttempt 清除预览，继续复用原场景、分数、音频和剩余准备时间，沿 NativeResume 或 Scheduling 恢复。区间设置不再触发重载。实机验证暂停改区间、改速、继续和重开。
