# OwnedLoadingDifficultyAppearance.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedLoadingDifficultyAppearance.cs`
> SHA256：`8F3E56CB6C96D68733E0C585DA2E19E32DFB100472CD910C28757CF7707E4EB6`
> 代码行数：183

## 当前难度主题色

仅在已确认的自制谱启动请求于 _GA/_hA 后读取真实谱档。根据原 _lA 同档素材绑定 Bg、Screen、LevelBg、Seperator、Box、JacketBg、JacketFrame、BackgroundLines，并用 C2D 颜色更新独立 BackgroundGlow。原素材名、透明度、图案层级和非主题区域继续沿原版。长名用原 FastText 值参数更新，保留原文字颜色；完成、失败和换绑归还字体、文本和视觉资源。

其余段落为历史记录。

## 2026-12-08 实机反馈修订

LoadingTransition 在原难度显示准备后读取本档长名和标题颜色，更新本档文本及已确认的 C2D 背板图层。复用已有材质换色及字形检查，退出、失败时恢复仍由此处应用的材质、字体和色值。

## 4fc930a 实机反馈修订

仅用 _lA 各槽明确供给的 LevelBg、Seperator、Box 与 JacketFrame 素材处理加载难度色。大背景和遮罩交原生路径。

## c886927 实机修订

原 _lA 的 DifficultyValue 与 DifficultyValueShadow 是独立节点；在真实谱档上只给第二层阴影写主题 RGB，清理随加载请求，原字形前景和等级文字继续使用原色。

## 背景默认加载与加载难度字色

真实 DifficultyValue 与 DifficultyValueShadow 分别沿原层 _FrA 发布前景主题浅色和原峰值的主题影色。保持原时序透明度，退出仅在颜色仍属于当次发布时还原 RGB。无自定义主题和原生曲不进入两节点绑定。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0011`, `IfceRef0035`, `IfceRef0041`, `IfceRef0048`, `IfceRef0110`, `IfceRef0127`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新加载层替换了旧过渡对象。隔离依赖旧层字段或回调的装饰，保留可用场景与原生显示。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 TransitionLayer，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
