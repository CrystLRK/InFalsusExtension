# CustomSongPaths.cs

> 源码：`InFalsusChartExt/CustomSong/Config/CustomSongPaths.cs`
> SHA256：`6DB6F4A8BDE9D00C74BC61CFAEF612B9887475D9AD9BF4DA861907F48481CF3D`
> 代码行数：163

## 职责与复核范围

自制曲库配置和选曲所用的路径、歌曲及难度状态。核目录边界、真实档位、进入与退出时的身份，不扩大到官谱解锁。

相关类型包括 CustomSongPaths。

复核入口包括 TryResolveFile, IsAudioPathValid, IsBackgroundPathValid, IsJacketPathValid, IsChartPathValid, EnsureTrailingSeparator。
