# OwnedReplayDifficultyAppearance.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedReplayDifficultyAppearance.cs`
> SHA256：`7E31D523BF6DDB2EE4B07E3CEF358A86A780B2CF7B55D980E2ECCEC98E8361D1`
> 代码行数：305

## 本轮显示修订

自制重演请求仅给当前场景的实际四档按钮和开始按钮设私有档位素材与颜色表。资源从真实原件准备，原 _PP / _JO 和 _Yl 继续发布状态。回收时恢复该实例的原表并销毁副本，释放纹理租约。

## 片头画幅、内嵌音轨与重演界面

对每档原 ratingText 的前景及阴影，只有原版泛型 SetText<int> 刚把同档整数写入渲染缓冲时才改为现有 if.sp。换档刷新后可在同场景申请重新发布，无须改等级数据或依赖自定义主题。

## 2026-12-14 启动映射

颜色属性通过可选委托成对读取与恢复。无读写对时跳过按钮配色，保留原有其他装饰。

本文件涉及的标识为 `IfceRef0070`, `IfceRef0173`, `IfceRef0174`, `IfceRef0175`, `IfceRef0176`, `IfceRef0177`, `IfceRef0178`, `IfceRef0179`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
