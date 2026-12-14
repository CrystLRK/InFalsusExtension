# PackAssetInstaller.cs

> 源码：`InFalsusChartExt/CustomSong/Install/PackAssetInstaller.cs`
> SHA256：`CC88279904B84FE57DE09EB46C8086B5E0471669F13F9056D2A24FB630057191`
> 代码行数：379

## 自制曲包样式与代次退役

Apply按实际PackSelectSceneAssets指针与语言去重；当前计划解析StylePackSlug/官方fallback模板，按八类VisualKeys加载只读图片并克隆自有材质，构造新packToAssets数组后发布。新增强根保存实际sourceAssets、原sourceStyles和唯一publishedStyles。RetireGeneration仅在当前数组仍等于自己发布对象时恢复原数组，然后销毁自有材质/纹理并清状态；未知所有者改变时拒绝退役，不销毁仍被他人引用的对象。Apply换语言/换实例前先完整退役，不从含已销毁自有材质的旧扩展数组继续复制。Dispose沿同一边界；FindStockPackId/FindStyleIndex/Build/CurrentLanguage等原选择与解码语义保持。

## 数据流、生命周期和测试

原版模板/AssetReference/官方资源不归本模块销毁；自有纹理/材质在源菜单卸载且事务准入后退役，旧编码镜像由外层Generation保留供恢复，不能把已销毁对象快照当回滚完成。本模块不单独提交代次或读写成绩/导航。测试T04/T06/T07/T10/T13/U03/U04：同ID资源替换、晚到旧Pending、语言刷新、完整恢复和反复往返。当前源码修改待双构建/实际Unity验证。

三项：按资源/计划/对象身份处理所有曲目，保护其它所有者；耦合仅本Mod资源，不卸载全局Hook；保持每帧有界处理和按需解码，退役清自有集合，无持续全库扫描。完整回退901daede/before ZIP/bundle；本轮未实际部署、生成游戏缓存或启动游戏。

## 2026-12-14 本轮变更与验证

ApplyVisuals 给完成和未完成背板选择独立材质。缺省复用 songSelect。OwnedMaterials 随曲库释放，单张背板约 8 MiB，验证切语言和重载。
