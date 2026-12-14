# PracticeSelectionLease.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSelectionLease.cs`
> SHA256：`8100EB69F8B6819662DD1F59D62EB1172190C6F03FEC9BCA75423F2E82851732`
> 代码行数：143

选曲输入栈首部必须是同一活动 SongSelectScene。只创建独占 UIModalStandalone 实例，借其 Take/Release 合同。禁用事件标记仅写自有实例，旧选择页对象保持。通过控制器、声道和实际 Sound 三重身份暂停与恢复现有选曲试听。关闭失败返回、源场景退役、输入换主均释放自有句柄。

试听读取使用与练习音频相同的安装模块 fmodstudio.dll。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0089`, `IfceRef0329`, `IfceRef0330`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
