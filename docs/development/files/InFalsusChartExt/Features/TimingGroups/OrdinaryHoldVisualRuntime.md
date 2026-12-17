# OrdinaryHoldVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/OrdinaryHoldVisualRuntime.cs`
> SHA256：`E399D972805C6E4555CDB48E6E738FAE7ABE7F360DAB2524BA2B536359A25D1C`
> 代码行数：699

Steam 1.0.7 的 Track.Update 保留原判定、每轨按住反馈、原模板三片网格生成及回池行为。当前层只在现有 Track 后置读取由原 Track 已提交的三个地面 Hold 队列，每条与同轨实际出场列表中的 Hold 一一对应。入池机器码将该租约写入 FIFO 的尾部，列表分轨正序下发。借用前要求同一世代、队列确有更新、条数相等、每个租约组件唯一且对象和 Transform 身份一致。

仅非主组有角度的原正向 Hold 替换显示，复制原几何、材质和属性，并保留实际落点。队列中未配置角度的普通 Hold 不换显示，但仍参与顺序定位。正负及区间内停速沿已存在的有符号曲线路径。仅当副本整组已准备好才停交原 renderer，下一帧在原池复用前复原。逐池副本上限为该 Track 实际同时匹配峰值，退场释放，不增加全局 Hook 或改判定。未获得完整一一对应的池保留当帧原画面。实机像素、反馈及峰值帧耗尚待确认。

## 2026-12-08 分组透明度

现有逐轨 FIFO 的显示替换也接收只有 Alpha 的非主组。先复制原三片和侧轨引导的现有网格及每帧属性，再以 OwnedHoldOpacity 应用同次组值。整份副本准备成功才停交源画面，原按住反馈、回池与判定保留。每个副本仅缓存实际使用的三片材质，销毁一起释放。

## 2026-12-12 练习控制四项反馈修订

变速练习保持流速开启时，复用中左右三路当帧 Hold 租用队列，核对版本、身份与父级。含组谱核对隐藏与负速归属。后段独立网格的纵向 UV 取本帧来源乘倍率，按压裁切同算，重复值跳过上传。组角度、透明度仍只处理一次。失败保留源显示，换局清理副本。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `OrdinaryHoldVisualRuntime`。普通 Hold 仍检查 TimingGroup 与轨道状态。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0265`, `IfceRef0333`, `IfceRef0366`, `IfceRef0375`, `IfceRef0376`, `IfceRef0381`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 轨道池、HUD 与回放版本提示

BeginFrame 和 PresentPool 按角色读取本代三池，ReadLeases 在包装前验证每个组件的具体原生类，继续整队列核对后才呈现。错配退回，Reset 保留原清理。覆盖 Tap 错池、三侧 Hold 和练习倍速切换。
