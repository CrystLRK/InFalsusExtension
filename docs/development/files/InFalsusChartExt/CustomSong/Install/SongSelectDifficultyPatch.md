# SongSelectDifficultyPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyPatch.cs`
> SHA256：`E83BE8199C07C44A32B1E0CBF8A0358AD05FF42DBE70105E13D0AA4F721BBAE0`
> 代码行数：89

## 1.0.0 普通选曲难度外观

原 _MN 前置预览更新保持。成功返回后将实际实例与 SongId 交给局部外观消费者，失败返回继续保持原绑定。无新的原生 detour。

## 4fc930a 实机反馈修订

现有 _MN 前置先解绑大卡和四槽的扩展外观，后置依据原调用结果取当前曲。小卡 _tS 仅在自身绑定前后通知外观模块，未接管原导航。
