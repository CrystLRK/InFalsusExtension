# OwnedCustomSceneFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomSceneFlow.cs`
> SHA256：`CA58D5AC957B61A2FC6211CF869D7BF9109C85812FF01CF587139341711F5CE8`
> 代码行数：181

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
