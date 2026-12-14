# ReplayNativeGroundReceipt.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNativeGroundReceipt.cs`
> SHA256：`2F3E3AABD5D517379F298E3980844675E36FCA062B341A7509CA58FEA99C7733`
> 代码行数：188

沿现有 AutoplayOutcomePatch 的 _Oz 前后观察当前手动玩家已绑定判定者。每个返回的调用交付同一原生输入所有者的前后值，包括六槽的按压、按住、已消费位和原事件时，以及裁切后天空横坐标与两边滚动方向量。按压的新消费通过前后位变化判断。保持调用次序及原调用时间，不从状态变化猜键释放事件、指针来源、触控或周期标签；方向量不是可重建的样本队列。无活动源时无原生读取。

同一判定调用额外携 _sg._A 原地面输入时钟。普通地面来源先绑定局，再取得完整已应用收据；暂停、换代及异常破坏收据时关闭自己的录制。

补读限位前游标。v2 纯地面暂以同一 _Oz 输入前后值认定锚点、消费阶段及无法证明的移动，数据不用于改判或反推鼠标轨迹。

同代 _pz 在原判定内部会改槽位时钟和已消费位。仍逐次核对输入及方向容器身份和 Pressed/Held 局内稳定，允许已核实的 LastInputSeconds 更新作为消费后的事实。

## 2026-12-14 字形及录制诊断

BeforeJudge 与 AfterJudge 分别测量观察耗时，保留原生判定开销边界。输入数组及按键变化首错只记类型。测试前后状态不一致与正常键鼠输入。

读取失败记录 after-read，不用无效的默认值推断玩家按键变化。

## 2026-12-14 回放末判与分段采样

BeforeJudge 与 AfterJudge 计时分别覆盖原有收据处理，指针、判定求值和状态入队顺序保持。验证同帧多次与无录制。

## 2026-12-14 性能优化收尾

BeforeJudge 与 AfterJudge 撤掉临时采样。保留原业务顺序及首错，验证同帧末判与关闭录制。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `ReplayNativeGroundReceipt`。保留核心布局、NativeRead 与 judgeOz 检查，不改录制数据。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0004`, `IfceRef0010`, `IfceRef0026`, `IfceRef0041`, `IfceRef0084`, `IfceRef0203`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
