# PracticeSelectionLease.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSelectionLease.cs`
> SHA256：`31F2CD0240CC15A9CD7BA3898D5FB0E171AA3470B13B8532C832C9CF90E0DDEB`
> 代码行数：155

选曲输入栈首部必须是同一活动 SongSelectScene。只创建独占 UIModalStandalone 实例，借其 Take/Release 合同。禁用事件标记仅写自有实例，旧选择页对象保持。通过控制器、声道和实际 Sound 三重身份暂停与恢复现有选曲试听。关闭失败返回、源场景退役、输入换主均释放自有句柄。

试听读取使用与练习音频相同的安装模块 fmodstudio.dll。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0089`, `IfceRef0329`, `IfceRef0330`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新判定、输入栈或场景层接口编译，未核实的设置与回放入口保持关闭。不得以绑定检查替代练习和回放实机验收。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-17 1.5 包内列表、界面与加载页

1.5 以有效接收者及场景身份判断练习、观看及归还。设置库另用本页所属输入组，不等待常驻层退栈。关闭只释放持有的门闩与自有槽。检查暂停、重试、返回和失焦。
