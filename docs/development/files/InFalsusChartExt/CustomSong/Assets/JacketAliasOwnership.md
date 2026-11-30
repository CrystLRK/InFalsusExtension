# JacketAliasOwnership.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Assets/JacketAliasOwnership.cs`
> SHA256：`4EE222CD80E20D59D784AE5C25E5759C95A477510AE80CF1D266B9774D804EAC`
> 代码行数：35

## 封面别名精确所有权

原TrySong/TryChart按原data指针、songID/alias与logical-owner核精确行索引，不用托管wrapper引用相等。新增只读SongCount/ChartCount/SongRows/ChartRows，供目标重载确认当前所有自定义行均有原所有者，拒绝第三方未知别名。原Add与查找语义不改，不返回可写字典API。对象仅本次库安装/资源服务持有，退役清根；字典查询有界，不逐帧重扫全库。

## 验证、三项和回退

测试映射T01/T04/T06/T07/T10/U03：官方对象/别名保护、同长度换库、每难度模板、未知所有者拒绝及失败无活跃写入。当前只实现待双构建/真实IL2CPP验证，不能称整库已发布。通用性按全部歌曲/别名和代次，无谱名特判；边界只自有新对象；性能需外层512MiB账本与2ms调度约束，实际尚未测。完整回退901daede/before ZIP/bundle，未改游戏/部署/远程。
