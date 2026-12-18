# OwnedCustomSceneFlow.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedCustomSceneFlow.cs`
> SHA256：`CB2F000CB2E83A2703762E6D04DDCD26759D0A7D35C8E66CF46C62F877B7F8C5`
> 代码行数：276

## 当前难度主题色

普通进场和重开仅在匹配的自制请求成功调用原 _qk 且既有安装步骤完成后，把谱档和目标实例交给局内徽记消费者。继续沿现有已验证请求与场景边界，不向 SongInfoContainer 原函数添加补丁。

其余段落为历史记录。

## 1.0.0 自制加载谱师

仅 PrepareLoad 在原 _GA/_hA 成功后、进入 _Bj 前准备选定难度的谱师副本。原回调失败按请求释放，成功交由原出场阶段收束。关内 Restart 保持既有转场。

自制正常起曲和即时重开在真实新场景的 _qk 成功且 Skynote 编译就绪后，把本次请求交给可选的 ReplayPlayerCapture。回放候选仅用现有请求、谱、场景所有权；完整原生观察源未注册时不创建录制。此回调只认证安装，原玩家输入的就绪、实际消费和自然终止仍由观察来源提供。

## 当前职责与入口（四项修复）

只在已有自有加载/重开_qk返回后检查Skynote绑定就绪；真实失败走request.Fail/Notify。

入口：PrepareLoad、Restart；SkynoteRuntime.RequireReady。

## 状态、所有权和性能

普通原版加载不接管；不移动Install或原_qk；半绑定局不继续标为完成。

## 原生与测试边界

F02/T04、T06；双构建，实际原生加载待用户。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F02：仅自有开始/重开在原_qk返回后确认所需Skynote完整绑定就绪；真实失败沿既有request.Fail/Notify边界，不把半绑定局继续标完成；原版正常加载不改。

## 2026-12-08 实机反馈修订

在该自制请求的原加载层准备时，用临时备用标题字体覆盖当前场景字段并归还。正式长难度名、素材颜色和对称谱师栏由各自有限生命周期拥有者安装。

## 4fc930a 实机反馈修订

自制谱首次进入和重开都在已确认请求的 _qk 外沿有限作用域准备标题备用字体。加载页局部配色接收该请求的真实档位。

显式 v2 请求在被加载的单个游玩场景中接入自己的判定驱动。普通起曲保留原调用链。

## 2026-12-10 回放修订

自制回放仅在提交原加载层前登记其曲档，完成回调结束该归属。普通自制谱不登记。

## 2026-12-13 跨侧键初始化

自制新局及重开在 _qk 返回后、录制或回放绑定前检查 FreeGround.RequireReady。跨侧键未还原时沿原失败出口中止，普通原版入口保持。

## 2026-12-13 启动立绘、时间组和连续渲染

普通和重演的自制模型装载沿作用域进入，退出即释放。

## 2026-12-14 字形及录制诊断

将本局请求和曲档传给准备入口，提交异常按请求退回，不修改计分。检查普通、自制回放和异象入口。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0008`, `IfceRef0009`, `IfceRef0012`, `IfceRef0013`, `IfceRef0023`, `IfceRef0033`, `IfceRef0035`, `IfceRef0043`, `IfceRef0063`, `IfceRef0064`, `IfceRef0070`, `IfceRef0071`, `IfceRef0073`, `IfceRef0075`, `IfceRef0076`, `IfceRef0077`, `IfceRef0080`, `IfceRef0081`, `IfceRef0082`, `IfceRef0084`, `IfceRef0086`, `IfceRef0088`, `IfceRef0116`, `IfceRef0117`, `IfceRef0118`, `IfceRef0119`, `IfceRef0120`, `IfceRef0121`, `IfceRef0122`, `IfceRef0123`, `IfceRef0124`, `IfceRef0125`, `IfceRef0126`, `IfceRef0127`, `IfceRef0128`, `IfceRef0129`, `IfceRef0130`, `IfceRef0131`, `IfceRef0132`, `IfceRef0133`, `IfceRef0134`, `IfceRef0135`, `IfceRef0136`, `IfceRef0137`, `IfceRef0138`, `IfceRef0139`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-14 自制评级

正常载入排除 bindReplay，普通重试在模型安装后重新申请独立资格，不依赖回放录制是否开启。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。

## 2026-12-17 Steam 1.5 首轮

自制选曲、重试和结算入口按新签名取值，进谱参数长 456 字节，歌曲和难度偏移分别为 360、440。复制包括 DiveRecord 字段，沿用所有权检查。

## 2026-12-17 1.5 进谱闪退修复

1.5 PrepareLoad 先撤上次自有显示，普通和遭遇互斥赋值后共用 Begin，已有歌、难度和请求直接传入 LayerLoadingView。自制回放共用这段。Complete/Abort 按 ID 回收，旧回调不影响新歌。旧版 Begin 保留。验证两个分支、失败和重试。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 TransitionLayer, SceneFlags，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
