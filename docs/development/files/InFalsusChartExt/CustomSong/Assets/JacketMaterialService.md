# JacketMaterialService.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Assets/JacketMaterialService.cs`
> SHA256：`087A57F097A0B5A146898790FA269E199EEFD159782900FDE02434B04EC82D63`
> 代码行数：628

## 自制封面资源与别名所有者

RegisterLibrary建立当前计划的DeferredSong队列，模板AssetReference只借用；Tick每帧最多8尝试/2应用，加载deadline、失败只影响目标歌曲，完成后刷新封面缓存。新增按RuntimeSongId+CustomSongPlan对象身份核对当前库，旧计划Pending不写新代。TryApply为各槽large/small图片创建自有纹理/材质和marker引用，BindingUndo按JacketAliasOwnership真实索引及别名身份恢复，失败释放本次PendingReference；TemplateMaterials只缓存借用原材质，Owned只含自有资源。RetireGeneration完整恢复本代bindings、刷新相应数据、注销本代marker并销毁自有纹理/材质、清Pending及模板借用缓存，保留全局Addressables Hook；只有Mod Dispose在Retire后调用Hook.Dispose。没有改原版封面逻辑。

## 数据流、生命周期和测试

原版模板/AssetReference/官方资源不归本模块销毁；自有纹理/材质在源菜单卸载且事务准入后退役，旧编码镜像由外层Generation保留供恢复，不能把已销毁对象快照当回滚完成。本模块不单独提交代次或读写成绩/导航。测试T04/T06/T07/T10/T13/U03/U04：同ID资源替换、晚到旧Pending、语言刷新、完整恢复和反复往返。当前源码修改待双构建/实际Unity验证。

三项：按资源/计划/对象身份处理所有曲目，保护其它所有者；耦合仅本Mod资源，不卸载全局Hook；保持每帧有界处理和按需解码，退役清自有集合，无持续全库扫描。完整回退901daede/before ZIP/bundle；本轮未实际部署、生成游戏缓存或启动游戏。

## 2026-11-30 库级别名所有者

LibraryOwnership从RegisterLibrary参数保存当前整库封面行清单，供事务检测未知别名；RetireGeneration完成后撤销该根。不能用该属性替代每行TryChart/TrySong检查。

## 2026-12-17 1.5 包内列表、界面与加载页

安装时按当前歌曲、蓝图和别名发布 JacketLargeTexture。同图多档复用，原有材质分开。发布失败按本次值逆序撤销。空库也轮转检查退役图，每帧上限四张。检查切歌、重载和晚归还。
