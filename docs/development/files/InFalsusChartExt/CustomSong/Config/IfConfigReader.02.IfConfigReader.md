# IfConfigReader.02.IfConfigReader.cs

> 源码：`InFalsusChartExt/CustomSong/Config/IfConfigReader.02.IfConfigReader.cs`
> SHA256：`1426C1654916DA35E21428233688C9280CB390364882E028A0F62AA69559F662`
> 代码行数：1191

## 1.0.0 四槽作者外观和三页显示

在原歌曲校验完成后共用 difficulty_style 可选读取器，外观字段错误只记录表现回落。

## 1.0.0 自制谱异象片头

一般读者共用可选的 anomaly MP4/四槽解析，文件错误保持原谱有效。

## 职责与拆分性质

原严格配置读取器；完整方法/字段/路径验证不变，不与启动读取器合并。

本轮仅源文件组织和兼容导入，不改业务方法/完整类型token，不新增配置、运行时依赖、原生入口或发行组件。当前物理候选位于output/candidates/20261129_code_split/source。

## 类型与方法

- 第37行：`internal static bool TryReadPack(`
- 第149行：`internal static bool TryReadSong(`
- 第313行：`private static JsonDocument ParseFile(`
- 第332行：`private static string ReadRequiredText(`
- 第341行：`private static string ReadText(`
- 第354行：`private static string ReadOptionalText(`
- 第368行：`private static int ReadInt(`
- 第386行：`private static bool TryProperty(`
- 第399行：`private static Faces ReadFaces(`
- 第497行：`private static void ReadFacesArray(`
- 第574行：`private static void ReadLanguageObject(`
- 第622行：`private static void FillBaseFromSets(`
- 第644行：`private static void FillSets(`
- 第661行：`private static string FirstNonEmpty(string[] values)`
- 第671行：`private static string[] SameFive(string text)`
- 第679行：`private static string[] ReadLanguageFaces(`
- 第729行：`private static string[] ReadPictureFaces(`
- 第762行：`private static string[] ReadAudioFaces(`
- 第793行：`private static string[] ReadFileFaces(`
- 第836行：`private static string[] ReadPictureDifficulties(`
- 第858行：`private static string[] ReadBackgroundDifficulties(`
- 第872行：`private static void ReadPreviewWindows(`
- 第932行：`private static void ReadWindow(`
- 第954行：`private static float ReadSeconds(`
- 第972行：`private static string[] ReadDifficultyTexts(`
- 第1016行：`private static int[] ReadDifficultyLevels(JsonElement root)`
- 第1048行：`private static string[] ReadDifficultySpecials(JsonElement root)`
- 第1066行：`private static string ReadSpecial(JsonElement token)`
- 第1083行：`private static Faces ReadCharterFaces(JsonElement root)`
- 第1129行：`private static ChartDesignerFace ReadChartDesigner(`
- 第1150行：`private static string[] ReadIllustratorFace(`
- 第1161行：`private static string ResolveFile(`

## 生命周期、所有权与原生访问

同原实现。Mod完整类型的私有字段、初始化、Harmony属性及原生临时写入/恢复保持一个所有者；未增删Hook。Converter模型只在模块导入/对象构造时使用，控件由原窗口拥有；媒体、临时目录、后台会话和发布事务没有移动。

## 性能和失败边界

原方法体/算法保持，不新增帧路径、扫描、图复制或第三方依赖。新增Python模块仅一次导入；错误类型由旧路径转出相同对象。失败/退出仍走原流程，不添加独立清理器。

## 对应验证与回退

output/analysis/code_split_20261129中的Roslyn源码token双条件比对、双加载器构建/解析后IL比较、Python AST/身份/pickle比对及既有回归。发行文件只读保留，不以候选重编译哈希相同作为保持行为的证据。回退使用本轮before完整快照与原稳定标签；实机由用户自行验收。

## 2026-12-14 本轮变更与验证

重载 TryReadPack 对 backingImage 使用原图片校验和多语回退。验证带图与缺省包。

## 2026-12-14 自制评级

TryReadSong 以共享 ReadConstants 获取定数和日志诊断，不改等级或缺项回退。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
