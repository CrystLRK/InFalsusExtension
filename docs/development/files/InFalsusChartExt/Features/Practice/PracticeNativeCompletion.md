# PracticeNativeCompletion.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeCompletion.cs`
> SHA256：`6155FA98072877AF839791D12A4F0FD2CBFCA7B29D389249541EB925181BBDB9`
> 代码行数：107

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0010`, `IfceRef0012`, `IfceRef0026`, `IfceRef0028`, `IfceRef0034`, `IfceRef0070`, `IfceRef0071`, `IfceRef0088`, `IfceRef0222`, `IfceRef0224`, `IfceRef0229`, `IfceRef0269`, `IfceRef0270`, `IfceRef0271`, `IfceRef0272`, `IfceRef0273`, `IfceRef0274`, `IfceRef0275`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
