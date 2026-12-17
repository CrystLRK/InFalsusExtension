# SongSelectionState.cs

> 源码：`InFalsusChartExt/CustomSong/Discovery/SongSelectionState.cs`
> SHA256：`188B0CCFC213C91849A89BBBD8647B98B5DD063FF0D4145871C73B04AB1B2720`
> 代码行数：58

## 职责与复核范围

自制曲库配置和选曲所用的路径、歌曲及难度状态。核目录边界、真实档位、进入与退出时的身份，不扩大到官谱解锁。

相关类型包括 SongSelectionState。

复核入口包括 TryGetDifficulty, Set, Reset, SlotOf, DifficultyForSlot。
