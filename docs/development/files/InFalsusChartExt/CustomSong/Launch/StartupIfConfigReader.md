# StartupIfConfigReader.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/StartupIfConfigReader.cs`
> SHA256：`17395D5956176531D2BBDE053BFDB338487D29C04A4C57A08CAFC3E29F753AC3`
> 代码行数：1215

## 1.0.0 四槽作者外观和三页显示

启动发现的独立容错继续决定可用槽；共用 difficulty_style 并把坏槽和坏叶追加原诊断。

## 1.0.0 自制谱异象片头

正式冷、热路径与普通 IfConfigReader 共用相同 anomaly 规则与容错。

## 2026-12-14 本轮变更与验证

启动 TryReadPack 接受 backingImage，保留原路径验证与 ContentDigests。验证冷启动有图与无图。

## 2026-12-14 自制评级

TryReadSong 在建库阶段调用同一读取器，错值只写本轮诊断，不阻止其他槽位。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
