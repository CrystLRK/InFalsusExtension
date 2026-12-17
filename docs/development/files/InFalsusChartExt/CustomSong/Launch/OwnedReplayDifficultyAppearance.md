# OwnedReplayDifficultyAppearance.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedReplayDifficultyAppearance.cs`
> SHA256：`83A8D6B89A2513446444BC7393FF433B2BD9C871C0CDBF23E2517AA763486E90`
> 代码行数：305

## 本轮显示修订

自制重演请求仅给当前场景的实际四档按钮和开始按钮设私有档位素材与颜色表。资源从真实原件准备，原 _PP / _JO 和 _Yl 继续发布状态。回收时恢复该实例的原表并销毁副本，释放纹理租约。

## 片头画幅、内嵌音轨与重演界面

对每档原 ratingText 的前景及阴影，只有原版泛型 SetText<int> 刚把同档整数写入渲染缓冲时才改为现有 if.sp。换档刷新后可在同场景申请重新发布，无须改等级数据或依赖自定义主题。

## 2026-12-14 启动映射

颜色属性通过可选委托成对读取与恢复。无读写对时跳过按钮配色，保留原有其他装饰。

本文件涉及的标识为 `IfceRef0070`, `IfceRef0173`, `IfceRef0174`, `IfceRef0175`, `IfceRef0176`, `IfceRef0177`, `IfceRef0178`, `IfceRef0179`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
