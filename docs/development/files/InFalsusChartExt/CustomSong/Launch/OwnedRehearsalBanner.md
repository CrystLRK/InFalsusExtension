# OwnedRehearsalBanner.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedRehearsalBanner.cs`
> SHA256：`5BB6F2BE01078AF882F412ECDC471A683FBBAF9151C1E849009CF5896C0AB523`
> 代码行数：366

## 8adddba 实机修订

以原 Addressables 条目异步装载原挑战场景的独立副本。待引擎 sceneLoaded 按 SceneInstance 的实际 handle 只保留 InitialAnimation 根，在 StorySongTransitionScene.Start 前撤其余根；限定同场景、同根的原映射节点套用原变体。使用原 WrappedPlayableDirector 开播及 PlayableGraph.IsDone 收束。实例持有加载/卸载句柄，取消仍消费已排队的场景激活后卸载。无自绘 Canvas 或固定横幅延时。此路径只由自制请求调用。

## 75b00d8 实机修订

同一私有场景的 InitialAnimation 先显首帧，跳过或播完片头后以原 _IfA 推进，并用 _A 判断完成。再启动原 VideoJacketAnimation，播放完才返回原选曲控制。副本中以已显示的曲卡复制标题、曲绘和作者，沿用原普通和 Boss 映射。私有副本的播放、设置与难度按钮没有输入归属。

## 2026-12-14 字形及录制诊断

重演副本先复用来源字体后排版。检查正文和阴影，不改原隐藏元素。
