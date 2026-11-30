# SkynoteNativeBridge.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteNativeBridge.cs`
> SHA256：`7A62245DE8EC209A695764107A5D6C8E0108F7C91354B59878326562746816A4`
> 代码行数：205

## 当前职责与数据流

独立原生呈现队列适配保持；PlayHit(int lane)只构造已核Tap type1事件，在+4写真实单Tap载体键位，交原GameScene._Mk按原音量/音色/去重播放。Miss及未成功队列不发命中音效；不创建额外FMOD声道。堆外呈现缓冲按每局Reset释放，音效缓冲stackalloc且有界。

## 验证与范围

本轮三项统一整改已开工；上述为实现状态，离线与双加载器验证待完成，不代表实机通过。回退原dev901daede及backups/unified_hotreload_skynote_linkplay_20261129。测试计划见统一定稿与Skynote J01—J05/A01—A02。

## 成员入口

- 第9行：`internal static class SkynoteNativeBridge`
- 第11行：`private static IntPtr _presentationQueuePtr, _presentationEnqueueMethod, _presentationTupleBuffer;`
- 第12行：`private static bool _queueErrorLogged;`
- 第13行：`private static int _errors;`
- 第14行：`internal static unsafe bool EnqueuePresentation(`
- 第50行：`internal static void WritePresentationTuple(`
- 第83行：`internal static bool EnsurePresentationQueue(`
- 第115行：`private static IntPtr FindPresentationEnqueue(`
- 第163行：`internal static void Reset()`
- 第173行：`private static DispatchCallback _dispatch;`
- 第174行：`internal static unsafe void PlayHit(int lane)`
- 第200行：`private static void LogError(string stage, Exception error)`
