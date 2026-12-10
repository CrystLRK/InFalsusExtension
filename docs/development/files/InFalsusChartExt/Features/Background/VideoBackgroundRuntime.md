# VideoBackgroundRuntime.cs

> 源码：`InFalsusChartExt/Features/Background/VideoBackgroundRuntime.cs`
> SHA256：`43C591AE84F58802C452A88B70F67F84914B66ED9D360F58E1B6473C1A4B2A29`
> 代码行数：189

拥有每局的视频解码器，以 APIOnly 取得可借用的解码贴图与显示画幅。准备、播放和失败信号归该实例，退出停播并释放对象。

## 2026-12-10 回放定位与 SETCOLOR

同一解码器只提交一次相位定位，观察 seekCompleted 与有效 frameReady 后恢复，结束清委托。
