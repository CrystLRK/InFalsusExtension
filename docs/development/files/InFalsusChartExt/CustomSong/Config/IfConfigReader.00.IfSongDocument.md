# IfConfigReader.00.IfSongDocument.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Config/IfConfigReader.00.IfSongDocument.cs`
> SHA256：`9B9533213CB8E247ACE1143CF4F1968F8DED6B8CE78ADC9E53936C02D1E1AB46`
> 代码行数：55

## 1.0.0 四槽作者外观和三页显示

歌曲发现中携带可选四槽外观，按实际可用槽并入自有待发布计划。

## 1.0.0 自制谱异象片头

保存四个可空且各自携带媒体解析状态的 AnomalyMedia 槽。

## 职责与拆分性质

歌曲配置数据载体，字段和默认值完全保持；所有者仍为原读取/发现流程。

本轮仅源文件组织和兼容导入，不改业务方法/完整类型token，不新增配置、运行时依赖、原生入口或发行组件。当前物理候选位于output/candidates/20261129_code_split/source。

## 类型与方法

## 生命周期、所有权与原生访问

同原实现。Mod完整类型的私有字段、初始化、Harmony属性及原生临时写入/恢复保持一个所有者；未增删Hook。Converter模型只在模块导入/对象构造时使用，控件由原窗口拥有；媒体、临时目录、后台会话和发布事务没有移动。

## 性能和失败边界

原方法体/算法保持，不新增帧路径、扫描、图复制或第三方依赖。新增Python模块仅一次导入；错误类型由旧路径转出相同对象。失败/退出仍走原流程，不添加独立清理器。

## 对应验证与回退

output/analysis/code_split_20261129中的Roslyn源码token双条件比对、双加载器构建/解析后IL比较、Python AST/身份/pickle比对及既有回归。发行文件只读保留，不以候选重编译哈希相同作为保持行为的证据。回退使用本轮before完整快照与原稳定标签；实机由用户自行验收。

## 2026-12-14 自制评级

TryReadSong 以共享 ReadConstants 获取定数和日志诊断，不改等级或缺项回退。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
