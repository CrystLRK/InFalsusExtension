# CustomLibraryOfficialBaseline.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryOfficialBaseline.cs`
> SHA256：`963A42FC7EE541519964EB58F507C9F297E0AC5A5668649CA08ABD7220969197`
> 代码行数：71

## 首次追加前官方边界

构造在首次custom追加前记录官方歌曲/曲包/两封面数组以及SongData/PackData强根所有者。Validate要求相同原生数据所有者，当前数量恰好等于官方边界+当前Mod已安装对象；逐官方ID/BaseName/Slug与当前custom RuntimeId逐项确认，拒绝未知追加或身份被覆盖，不把当前custom认作官方。它不保存/回滚官方成绩、DLC、解锁或一般存档。复制新数组时还须采用当前官方对象值，不能用启动快照覆盖正常更新。数组和数据owner均有托管/原生GC根，值身份不是仅靠裸地址。当前只是发布前事实与准入基础，不完成换库。

## 生命周期、性能和验证

仅custom启动/明确事务使用，原生数组/模板由实际数据对象持有，自有索引由Mod会话清理。三项：按全部已安装计划/空库/重复进入适用；不改原版方法，未知所有者拒绝；初始O(n)数据构建/验证，正常帧不重复全库扫描。测试映射热重载T01/T05/T06/T07/T10/U03；新边界待隔离检查/双构建，IL2CPP运行与实机未通过。源码/文档同批；完整回退901daede/before ZIP/bundle，无实际游戏/缓存/部署/远程写入。
