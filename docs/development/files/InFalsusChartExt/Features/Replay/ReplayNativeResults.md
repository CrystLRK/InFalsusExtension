# ReplayNativeResults.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNativeResults.cs`
> SHA256：`7AB04C70F2BB6206A1C80EEF2CA1F7E27F92FB57D638205A3CC90F0FD1E226A8`
> 代码行数：278

## 2026-12-10 回放修订

认领该原版回放结算实际实例的重开。源场景卸载时立即释放自己的事件和作用域，允许同一录像的新结果接管。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0009`, `IfceRef0012`, `IfceRef0034`, `IfceRef0047`, `IfceRef0064`, `IfceRef0070`, `IfceRef0071`, `IfceRef0072`, `IfceRef0088`, `IfceRef0116`, `IfceRef0117`, `IfceRef0167`, `IfceRef0272`, `IfceRef0275`, `IfceRef0331`, `IfceRef0332`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-17 1.5 包内列表、界面与加载页

提交、进入原生结算时复核存档和非街机。观看前校验保护安装。仅目标结果 Start 期间核实例与三个保存回调指针，异常走原恢复。普通成绩不改。
