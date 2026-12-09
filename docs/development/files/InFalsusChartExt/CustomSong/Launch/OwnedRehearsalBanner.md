# OwnedRehearsalBanner.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedRehearsalBanner.cs`
> SHA256：`F6A11B48C40DE7338B177896E8A54CE2AF04612C285DDF7A4B340F4FFBBA9F28`
> 代码行数：259

## 8adddba 实机修订

以原 Addressables 条目异步装载原挑战场景的独立副本。待引擎 sceneLoaded 按 SceneInstance 的实际 handle 只保留 InitialAnimation 根，在 StorySongTransitionScene.Start 前撤其余根；限定同场景、同根的原映射节点套用原变体。使用原 WrappedPlayableDirector 开播及 PlayableGraph.IsDone 收束。实例持有加载/卸载句柄，取消仍消费已排队的场景激活后卸载。无自绘 Canvas 或固定横幅延时。此路径只由自制请求调用。
