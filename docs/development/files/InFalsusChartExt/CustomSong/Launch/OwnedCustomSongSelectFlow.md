# OwnedCustomSongSelectFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomSongSelectFlow.cs`
> SHA256：`D0C3EC9B8F2078DEE11F7C6837E2884A9EF87A1C2C353221F51DDF08471630F7`
> 代码行数：278

## 1.0.0 自制谱异象片头

原可玩门、设置确认和教程完成后进入自制片头，结束后沿 ContinuePlay 的原起曲音效与交接。

## 2026-12-08 实机反馈修订

最终本档确认后只提交既有自制游玩流程，片头在新的独立难度选择阶段处理。保留原教程确认、设置、播放音效、源身份和正式载入。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0008`, `IfceRef0009`, `IfceRef0012`, `IfceRef0013`, `IfceRef0033`, `IfceRef0043`, `IfceRef0044`, `IfceRef0056`, `IfceRef0057`, `IfceRef0064`, `IfceRef0065`, `IfceRef0066`, `IfceRef0067`, `IfceRef0068`, `IfceRef0076`, `IfceRef0077`, `IfceRef0080`, `IfceRef0081`, `IfceRef0082`, `IfceRef0084`, `IfceRef0087`, `IfceRef0117`, `IfceRef0135`, `IfceRef0140`, `IfceRef0141`, `IfceRef0142`, `IfceRef0143`, `IfceRef0144`, `IfceRef0145`, `IfceRef0146`, `IfceRef0147`, `IfceRef0148`, `IfceRef0149`, `IfceRef0150`, `IfceRef0151`, `IfceRef0152`, `IfceRef0153`, `IfceRef0154`, `IfceRef0155`, `IfceRef0156`, `IfceRef0157`, `IfceRef0158`, `IfceRef0159`, `IfceRef0160`, `IfceRef0161`, `IfceRef0162`, `IfceRef0163`, `IfceRef0164`, `IfceRef0165`, `IfceRef0166`, `IfceRef0167`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

自制选曲使用 TutorialFlagsV2、LayerCanvas 弹窗、快速设置和新版场景标志。原版曲目保留原入口。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 UiSettingsLayer, UiModal, SceneFlags，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
