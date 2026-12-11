# VideoBackgroundRuntime.cs

> 源码：`InFalsusChartExt/Features/Background/VideoBackgroundRuntime.cs`
> SHA256：`2CA0BDA09A07A186D616EBC496604376BBE975E15A570A78F985545360501FF3`
> 代码行数：229

拥有每局的视频解码器，以 APIOnly 取得可借用的解码贴图与显示画幅。准备、播放和失败信号归该实例，退出停播并释放对象。

## 2026-12-10 回放定位与 SETCOLOR

同一解码器只提交一次相位定位，观察 seekCompleted 与有效 frameReady 后恢复，结束清委托。

## 2026-12-11 回放倍速

仅回放调用时改变播放器倍率及可追帧行为，停止回放后恢复当前实例属性。

## 2026-12-11 回放倍速的验收自查

视频起播点之前的回放定位也走已有首帧准备流程，暂停仍由回放会话持有。
