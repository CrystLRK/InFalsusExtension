# PracticeCustomSelection.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeCustomSelection.cs`
> SHA256：`AAA1D4C185DA4F1B09BFBB671B2FE983E1301DED5615BC0C4DD90292FD1ECFDA`
> 代码行数：195

复用真实可输入选曲列表的当前行，校对行曲 ID 与实际选中 ID，输出曲 ID、BaseName 和难度标志。自制捕获继续核库世代、曲目、实际槽和已冻结蓝图，音频继续取相应槽的本地路径及现有租约。原曲适配仅复用公共行读取。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0056`, `IfceRef0057`, `IfceRef0066`, `IfceRef0067`, `IfceRef0068`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
