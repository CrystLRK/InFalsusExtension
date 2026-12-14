# SkynoteInput.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteInput.cs`
> SHA256：`AECBF82512DA19E906D0F48CECF9D3F18F6BED51A562C0B8D9EBAE6B7768ED80`
> 代码行数：108

## 现行职责（2026-12-01 直接材质Shader引用）

新增只含原游玩==2和非暂停的GameplayGate；原手动Gate仍Application.isFocused && GameplayGate。事件捕获/ReadAction/ObserveGate/失焦Suppress清pending/重arm/Start/Stop均不改，后台左键/滚轮不能命中，新增门禁只供自有自动判定使用。不改InputSystem全局设置或Application运行模式，无新事件/资源/扫描，验证需覆盖失焦清pending和恢复首帧不误击。

## 所有权、性能与测试

只读当前Flick模板字段，不改原版组件或材质；Geometry/定位/判定/计分/音效不变。至多16来源检查一次、每owner成功取证最多2条，验证后移除成功取证、保留失败提示；共享有限资源和双层owner清理保持。对应实际生产源码链接检查/Find空负对照/原材质不变/来源隔离/原几何位置回归/双构建；Unity原生与GPU仍待用户。回退本轮implementation-before及完整配套。

## 历史（冲突以现行职责为准）

## Skynote 当前实现（2026-11-29）

仅含可判定Skynote的一局由Start订阅InputSystem.onEvent；OnInputEvent只读State/Delta原始Mouse字段，左键按下边沿或双向滚轮写本帧动作位。读取本事件覆盖字段，部分delta不模拟释放；不依赖被额外InputSystem.Update清除的wasPressedThisFrame/当前scroll，不标handled、不写设备/普通输入状态。ReadAction同帧一次广播；暂停/失焦和恢复首帧丢弃，跨帧不重放。Stop撤销同一委托；一个进程保留一个无chart引用的静态委托，撤销异常时保持注册身份但停用回调，防重复订阅；异常局部停用且英文限量日志。每事件常数读取，无事件队列/跨局指针/全谱扫描。测试映射原始事件夹具的双更新清空、局部事件、长按/滚轮/暂停/重进/重复注册与双loader；实际交互仍待验。

类型与方法：
- internal static void ObserveGate()
- internal static void Start()
- private static void OnInputEvent(InputEventPtr inputEvent, InputDevice device)
- internal static bool ReadAction()
- internal static void Suppress()
- internal static void Stop()

设备动作另受 ENGINE 天空输入归属门禁，既在读取 InputSystem 事件时检查，也在消费缓存动作时检查。GROUND ONLY 的左键与滚轮保持；不修改 Unity 全局输入事件和菜单。

观看局拒绝设备左键和滚轮进入游玩动作，保留独立程序输入。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0010`, `IfceRef0026`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
