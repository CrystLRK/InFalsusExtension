# SongSelectDifficultyPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyPatch.cs`
> SHA256：`8E7841331D5771E4D611468A2E4B2EE50FCFC31FA4A2157C38044E7FCBC11B92`
> 代码行数：104

## 1.0.0 普通选曲难度外观

原 _MN 前置预览更新保持。成功返回后将实际实例与 SongId 交给局部外观消费者，失败返回继续保持原绑定。无新的原生 detour。

## 4fc930a 实机反馈修订

现有 _MN 前置先解绑大卡和四槽的扩展外观，后置依据原调用结果取当前曲。小卡 _tS 仅在自身绑定前后通知外观模块，未接管原导航。

## 0591d3d 实机反馈修订

MainActionButton._Yl 的前后通知用于同一 SongSelectScene 的实际开始按钮。切曲入口 _MN 仍负责原选曲过程及现有信息绑定，未选用的原版 MainActionButton 始终走原流程。
