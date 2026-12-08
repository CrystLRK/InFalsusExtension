# SongSelectDifficultyAppearance.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyAppearance.cs`
> SHA256：`3C0D4C37AD18E1B811826CAB34A07C4B7FEFD34F31A8D4E6D36E45AF9C059B48`
> 代码行数：324

## 1.0.0 普通选曲难度外观

按已核构建、_MN 实际 SongId、已发布库对象和原按钮难度准入。只在开启的四槽上从实际 UIButton SideCar 的 active/selected 直接子节点匹配原本地化缩写 key，更新成对 FastText 的文字和单色 RGB。单色 Alpha、C2D 及共享材质由原路径持有。引用仅属于当前选曲场景，换曲、换代、槽禁用、退场及卸载释放；恢复比较可观察的覆盖值，保留期间独立的写入。无每帧扫描。本地双加载器、Steam 实包及外置生命周期夹具见第5项子批验收。
