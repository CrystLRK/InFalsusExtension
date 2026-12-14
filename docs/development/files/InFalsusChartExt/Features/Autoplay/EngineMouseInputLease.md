# EngineMouseInputLease.cs

> 源码：`InFalsusChartExt/Features/Autoplay/EngineMouseInputLease.cs`
> SHA256：`507459C537C917E01B020546E9511997BC9425E5A35FCB716E8E3DF6B3FA3A04`
> 代码行数：219

当前 GameScene 以 _ivA=true 注册在原版常收列表。ENGINE 在同一个 InputManager 中先挂独立常收接收器并核对注册，再移除本次 GameScene 的常收登记。按键回到原场景的两个公开入口，鼠标波形、按钮和滚轮无游戏接收动作。菜单继续由原派发控制。

验证常收标志和两个键盘虚槽属于独立接收器，四个鼠标槽与置顶标志仍来自原基类。挂接时和释放时读取原常收列表。切换模式后只为仍存活且仍是当前游戏的场景恢复原登记；失败时回滚已完成的交换。未更改全局输入事件或原游戏方法。

托管包装器将常收标志显示为 AlwaysReceiveInputEvents。双加载器的 ClassInjector 按原生名称 _ivA 接入，接管前仍读取实例虚槽确认。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-14 本轮变更与验证

Melon 首次获取租约时注册 EngineKeyboardInputReceiver，沿原输入归属释放。验证退出 ENGINE 后手动游玩。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `EngineMouseInputLease`。ENGINE 鼠标接管保留核心布局及接收器归属检查。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0111`, `IfceLookup0112`, `IfceLookup0113`, `IfceLookup0114`, `IfceLookup0115`, `IfceLookup0116`, `IfceLookup0117`, `IfceLookup0118`, `IfceRef0034`, `IfceRef0243`, `IfceRef0244`, `IfceRef0245`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
