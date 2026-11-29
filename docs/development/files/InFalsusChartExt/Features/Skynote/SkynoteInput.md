# SkynoteInput.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteInput.cs`
> SHA256：`9AFBFEEC4096E0CBE2A1BBC0C1490AF229E9838480E15FE1E7C1030C48E82060`
> 代码行数：105

## Skynote 当前实现（2026-11-29）

仅含可判定Skynote的一局由Start订阅InputSystem.onEvent；OnInputEvent只读State/Delta原始Mouse字段，左键按下边沿或双向滚轮写本帧动作位。读取本事件覆盖字段，部分delta不模拟释放；不依赖被额外InputSystem.Update清除的wasPressedThisFrame/当前scroll，不标handled、不写设备/普通输入状态。ReadAction同帧一次广播；暂停/失焦和恢复首帧丢弃，跨帧不重放。Stop撤销同一委托；一个进程保留一个无chart引用的静态委托，撤销异常时保持注册身份但停用回调，防重复订阅；异常局部停用且英文限量日志。每事件常数读取，无事件队列/跨局指针/全谱扫描。测试映射原始事件夹具的双更新清空、局部事件、长按/滚轮/暂停/重进/重复注册与双loader；实际交互仍待验。

类型与方法：
- internal static void ObserveGate()
- internal static void Start()
- private static void OnInputEvent(InputEventPtr inputEvent, InputDevice device)
- internal static bool ReadAction()
- internal static void Suppress()
- internal static void Stop()
