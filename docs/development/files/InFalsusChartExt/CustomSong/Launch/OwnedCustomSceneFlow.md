# OwnedCustomSceneFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomSceneFlow.cs`
> SHA256：`DA52E47AF75BD32263EB1325C3C29FEA7F5425BC17B560ADC87CDF365FE18D9C`
> 代码行数：200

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
