# OwnedDifficultyAvailabilityClone.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Discovery/OwnedDifficultyAvailabilityClone.cs`
> SHA256：`BDDEC49792AAAB1700E72FA1B7E844F1CD1F465D4AB7801BE91AD781E9076DCB`
> 代码行数：138

## 当前职责与入口

完整复制同源原生_UoA的1132字节，SHA86348A66AE88FB512556B0FADEDF60AA3F192CC2EA4EE79FCD5A6274368BE64D；只在独立副本将3E5处744A改EB4A跳过角色Rating门槛，其余流程保持。Iced Decoder读取原始位移字段，只重写相对分支/RIP地址，保留全部前缀/长度/偏移，不重新编码指令；核RUNTIME_FUNCTION完整边界、prologue指令偏移和无EH flags；近image下方至多256MiB内固定64KiB步进分配16KiB，独立unwind注册，代码RW到RX，清缓存。Dispose注销并释放固定块，失败清理。原生代码/Rating不改，官谱不调用副本。离线双Iced解码/地址语义/异常表验证，实机待用户。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 2026-12-14 启动映射

只读当前 Availability 中的完整方法摘要，保持原函数长度、分支与重定位检查。只处理原有独立副本。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新 Profile 核对自制难度独立副本的函数大小、摘要和分支位置。身份和谱面存在性检查保留，原函数不改。
